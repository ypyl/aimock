using System.Security.Cryptography;
using System.Text;
using Aimock;
using Microsoft.Extensions.Options;
using System.Text.Json;

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.Configure<AimockOptions>(builder.Configuration.GetSection("Aimock"));
builder.Services.AddSingleton<RecordingsStore>();
builder.Services.AddHttpClient("upstream");

var app = builder.Build();

var options = app.Services.GetRequiredService<IOptions<AimockOptions>>().Value;
var store = app.Services.GetRequiredService<RecordingsStore>();
var http = app.Services.GetRequiredService<IHttpClientFactory>();

if (!AimockOptions.ValidModes.Contains(options.Mode, StringComparer.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        $"Unknown mode '{options.Mode}'. Expected one of: {string.Join(", ", AimockOptions.ValidModes)}.");
}

app.Logger.LogInformation("aimock running in {Mode} mode; recordings in {Path}",
    options.Mode, Path.GetFullPath(options.RecordingsPath));

app.MapGet("/healthz", () => Results.Json(new { mode = options.Mode }));

app.MapGet("/v1/models", () => Results.Text(
    FakeResponses.ModelList(options.FakeModel), "application/json"));

app.MapPost("/v1/chat/completions", async (HttpRequest request, HttpResponse response) =>
{
    using var bodyReader = new StreamReader(request.Body, Encoding.UTF8);
    var body = await bodyReader.ReadToEndAsync();

    if (string.IsNullOrWhiteSpace(body))
    {
        return Results.BadRequest(new { error = new { message = "Request body is required." } });
    }

    JsonDocument? doc = null;
    try
    {
        doc = JsonDocument.Parse(body);
    }
    catch (JsonException)
    {
        return Results.BadRequest(new { error = new { message = "Request body is not valid JSON." } });
    }

    var wantsStream = doc.RootElement.ValueKind == JsonValueKind.Object
        && doc.RootElement.TryGetProperty("stream", out var stream)
        && stream.ValueKind == JsonValueKind.True;

    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();

    return options.Mode.ToLowerInvariant() switch
    {
        "fake" => FaultResult(options, hash, response) is { } fault
            ? fault
            : wantsStream
                ? Results.Stream(
                    async output =>
                    {
                        foreach (var chunkEvent in FakeResponses.StreamEvents(body, options.FakeModel))
                        {
                            await output.WriteAsync(Encoding.UTF8.GetBytes(chunkEvent + "\n\n"));
                            await output.FlushAsync();
                        }
                    }, "text/event-stream")
                : Results.Text(
                FakeResponses.ChatCompletion(body, options.FakeModel), "application/json"),

        "replay" => ReplayResult(store, hash),

        "record" => await RecordAsync(http, options, store, request, body, hash, "/chat/completions"),

        _ => Results.BadRequest(new { error = new { message = $"Unknown mode '{options.Mode}'." } }),
    };
});

static IResult ReplayResult(RecordingsStore store, string hash) =>
    store.Find(hash) is { } recording
        ? Results.Text(recording.Response, recording.ContentType ?? "application/json", statusCode: recording.Status)
        : Results.Json(new
        {
            error = new
            {
                message = $"No recording for this request (hash {hash}). "
                    + "Record it first, or run in fake mode.",
                type = "aimock_replay_miss",
            },
        }, statusCode: StatusCodes.Status404NotFound);

static async Task<IResult> ResponsesAsync(
    IHttpClientFactory http, AimockOptions options, RecordingsStore store, HttpRequest request, string body)
{
    using var doc = JsonDocument.Parse(body);

    if (doc.RootElement.ValueKind == JsonValueKind.Object
        && doc.RootElement.TryGetProperty("stream", out var stream)
        && stream.ValueKind == JsonValueKind.True)
    {
        return Results.BadRequest(new
        {
            error = new { message = "Streaming is not supported on /v1/responses yet. Send stream=false." },
        });
    }

    var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(body)))
        .ToLowerInvariant();

    return options.Mode.ToLowerInvariant() switch
    {
        "fake" => Results.Text(
            FakeResponses.ResponsesCompletion(body, options.FakeModel), "application/json"),

        "replay" => ReplayResult(store, hash),

        "record" => await RecordAsync(http, options, store, request, body, hash, "/responses"),

        _ => Results.BadRequest(new { error = new { message = $"Unknown mode '{options.Mode}'." } }),
    };
}

static IResult? FaultResult(AimockOptions options, string hash, HttpResponse response)
{
    if (options.FaultRate <= 0)
    {
        return null;
    }

    // The request hash decides, deterministically: its first 8 hex digits are a
    // uniform fraction, and a trip is any fraction below the configured rate.
    var fraction = long.Parse(hash[..8], System.Globalization.NumberStyles.HexNumber)
        / (double)0x1_0000_0000L;
    if (fraction >= options.FaultRate)
    {
        return null;
    }

    var kind = options.FaultKind.ToLowerInvariant() switch
    {
        "429" => 0,
        "500" => 1,
        "malformed" => 2,
        _ => Convert.ToInt32(hash.Substring(8, 2), 16) % 3, // cycle
    };

    return kind switch
    {
        0 => RateLimited(response),
        1 => Results.Json(
            new { error = new { message = "The server had an error while processing your request. (aimock fault)", type = "server_error" } },
            statusCode: StatusCodes.Status500InternalServerError),
        _ => Results.Text("aimock fault: this body is intentionally not JSON{{", "application/json"),
    };

    static IResult RateLimited(HttpResponse response)
    {
        response.Headers["Retry-After"] = "1";
        return Results.Json(
            new { error = new { message = "Rate limit reached for requests. (aimock fault)", type = "rate_limit_error" } },
            statusCode: StatusCodes.Status429TooManyRequests);
    }
}

static async Task<IResult> RecordAsync(
    IHttpClientFactory http, AimockOptions options, RecordingsStore store,
    HttpRequest request, string body, string hash, string upstreamPath)
{
    var url = options.UpstreamBaseUrl.TrimEnd('/') + upstreamPath;
    using var upstream = new HttpRequestMessage(HttpMethod.Post, url)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    // Use the configured key when present; otherwise forward the caller's key.
    if (!string.IsNullOrWhiteSpace(options.UpstreamApiKey))
    {
        upstream.Headers.Authorization = new("Bearer", options.UpstreamApiKey);
    }
    else if (request.Headers.Authorization.Count > 0)
    {
        upstream.Headers.Authorization = new("Bearer", request.Headers.Authorization.ToString()["Bearer ".Length..].Trim());
    }

    foreach (var (name, value) in options.UpstreamHeaders)
    {
        upstream.Headers.TryAddWithoutValidation(name, value);
    }

    using var client = http.CreateClient("upstream");
    using var response = await client.SendAsync(upstream);
    var responseBody = await response.Content.ReadAsStringAsync();

    store.Save(new Recording
    {
        Hash = hash,
        Request = body,
        Status = (int)response.StatusCode,
        ContentType = response.Content.Headers.ContentType?.MediaType,
        Response = responseBody,
    });

    return Results.Text(responseBody, response.Content.Headers.ContentType?.MediaType ?? "application/json",
        statusCode: (int)response.StatusCode);
}

app.MapPost("/v1/responses", async (HttpRequest request) =>
{
    using var bodyReader = new StreamReader(request.Body, Encoding.UTF8);
    var body = await bodyReader.ReadToEndAsync();

    if (string.IsNullOrWhiteSpace(body))
    {
        return Results.BadRequest(new { error = new { message = "Request body is required." } });
    }

    try
    {
        return await ResponsesAsync(http, options, store, request, body);
    }
    catch (JsonException)
    {
        return Results.BadRequest(new { error = new { message = "Request body is not valid JSON." } });
    }
});

app.Run();

/// <summary>Exposed for WebApplicationFactory in tests.</summary>
public partial class Program { }
