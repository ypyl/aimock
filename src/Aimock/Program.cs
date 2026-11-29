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

app.MapPost("/v1/chat/completions", async (HttpRequest request) =>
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
        "fake" => wantsStream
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

        "replay" => store.Find(hash) is { } recording
            ? Results.Text(recording.Response, recording.ContentType ?? "application/json", statusCode: recording.Status)
            : Results.Json(new
            {
                error = new
                {
                    message = $"No recording for this request (hash {hash}). "
                        + "Record it first, or run in fake mode.",
                    type = "aimock_replay_miss",
                },
            }, statusCode: StatusCodes.Status404NotFound),

        "record" => await RecordAsync(http, options, store, request, body, hash),

        _ => Results.BadRequest(new { error = new { message = $"Unknown mode '{options.Mode}'." } }),
    };
});

static async Task<IResult> RecordAsync(
    IHttpClientFactory http, AimockOptions options, RecordingsStore store,
    HttpRequest request, string body, string hash)
{
    var url = options.UpstreamBaseUrl.TrimEnd('/') + "/chat/completions";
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

app.Run();

/// <summary>Exposed for WebApplicationFactory in tests.</summary>
public partial class Program { }
