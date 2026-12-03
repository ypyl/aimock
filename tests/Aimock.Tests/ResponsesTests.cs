using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Aimock.Tests;

public sealed class ResponsesTests : IDisposable
{
    private readonly string _recordings =
        Path.Combine(Path.GetTempPath(), "aimock-tests-" + Guid.NewGuid().ToString("N"));

    private WebApplicationFactory<Program> Factory(string mode, FakeUpstreamHandler? upstream = null)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Aimock:Mode", mode);
            b.UseSetting("Aimock:RecordingsPath", _recordings);
            b.UseSetting("Aimock:UpstreamApiKey", "test-key");
            if (upstream is not null)
            {
                b.ConfigureTestServices(services =>
                    services.AddHttpClient("upstream")
                        .AddHttpMessageHandler(_ => upstream));
            }
        });
        return factory;
    }

    private static async Task<(HttpStatusCode Status, string Body)> PostResponsesAsync(
        WebApplicationFactory<Program> factory, string body) =>
        await PostResponsesToAsync(factory, "/v1/responses", body);

    private static async Task<(HttpStatusCode Status, string Body)> PostResponsesToAsync(
        WebApplicationFactory<Program> factory, string path, string body)
    {
        var response = await factory.CreateClient().PostAsync(
            path,
            new StringContent(body, Encoding.UTF8, "application/json"));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static string OutputText(string body) =>
        JsonDocument.Parse(body).RootElement.GetProperty("output")[0]
            .GetProperty("content")[0].GetProperty("text").GetString()!;

    private static string ResponsesBody(bool stream = false, object? text = null) =>
        JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            input = new object[]
            {
                new
                {
                    role = "user",
                    content = new object[] { new { type = "input_text", text = "hello responses" } },
                },
            },
            stream,
            text,
        });

    [Fact(DisplayName = "A responses request gets a completed response echoing the last user input")]
    public async Task A_responses_request_gets_a_completed_response_echoing_the_input()
    {
        using var factory = Factory("fake");

        var (status, body) = await PostResponsesAsync(factory, ResponsesBody());

        Assert.Equal(HttpStatusCode.OK, status);
        var root = JsonDocument.Parse(body).RootElement;
        Assert.Equal("response", root.GetProperty("object").GetString());
        Assert.Equal("completed", root.GetProperty("status").GetString());
        Assert.StartsWith("resp-", root.GetProperty("id").GetString());
        Assert.Contains("hello responses", OutputText(body));
    }

    [Fact(DisplayName = "An identical responses request returns the same id")]
    public async Task An_identical_responses_request_returns_the_same_id()
    {
        using var factory = Factory("fake");
        var body = ResponsesBody();

        var (_, first) = await PostResponsesAsync(factory, body);
        var (_, second) = await PostResponsesAsync(factory, body);

        var firstId = JsonDocument.Parse(first).RootElement.GetProperty("id").GetString();
        var secondId = JsonDocument.Parse(second).RootElement.GetProperty("id").GetString();
        Assert.Equal(firstId, secondId);
    }

    [Fact(DisplayName = "A responses request with a json_schema text format returns conforming JSON")]
    public async Task A_json_schema_text_format_returns_conforming_json()
    {
        using var factory = Factory("fake");
        var body = ResponsesBody(text: new
        {
            format = new
            {
                type = "json_schema",
                schema = new
                {
                    type = "object",
                    required = new[] { "name" },
                    properties = new { name = new { type = "string" } },
                },
            },
        });

        var (status, responseBody) = await PostResponsesAsync(factory, body);

        Assert.Equal(HttpStatusCode.OK, status);
        var text = JsonDocument.Parse(OutputText(responseBody)).RootElement;
        Assert.Equal("name", text.GetProperty("name").GetString());
    }

    [Fact(DisplayName = "A responses request with a json_object text format returns a JSON object")]
    public async Task A_json_object_text_format_returns_a_json_object()
    {
        using var factory = Factory("fake");
        var body = ResponsesBody(text: new { format = new { type = "json_object" } });

        var (status, responseBody) = await PostResponsesAsync(factory, body);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(JsonValueKind.Object, JsonDocument.Parse(OutputText(responseBody)).RootElement.ValueKind);
    }

    [Fact(DisplayName = "A streaming responses request is rejected with a clear error")]
    public async Task A_streaming_responses_request_is_rejected()
    {
        using var factory = Factory("fake");

        var (status, body) = await PostResponsesAsync(factory, ResponsesBody(stream: true));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Contains("Send stream=false", body);
    }

    [Fact(DisplayName = "A responses request is recorded and replayed")]
    public async Task A_responses_request_is_recorded_and_replayed()
    {
        const string canned = """{"id":"resp-real","object":"response","status":"completed"}""";
        var body = ResponsesBody();
        using var upstream = new FakeUpstreamHandler(canned);

        using (var recorder = Factory("record", upstream))
        {
            var (status, responseBody) = await PostResponsesAsync(recorder, body);
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(canned, responseBody);
        }

        Assert.EndsWith(
            "/responses",
            upstream.LastRequest?.RequestUri?.AbsolutePath ?? "no-uri");

        using var replayer = Factory("replay");
        var (replayStatus, replayBody) = await PostResponsesAsync(replayer, body);
        Assert.Equal(HttpStatusCode.OK, replayStatus);
        Assert.Equal(canned, replayBody);
    }

    [Fact(DisplayName = "A responses request under a gateway prefix is answered")]
    public async Task A_responses_request_under_a_gateway_prefix_is_answered()
    {
        using var factory = Factory("fake");

        var (plainStatus, plain) = await PostResponsesAsync(factory, ResponsesBody());
        var (prefixedStatus, prefixed) =
            await PostResponsesToAsync(factory, "/openai/va/responses", ResponsesBody());

        Assert.Equal(HttpStatusCode.OK, plainStatus);
        Assert.Equal(HttpStatusCode.OK, prefixedStatus);
        Assert.Equal(
            JsonDocument.Parse(plain).RootElement.GetProperty("id").GetString(),
            JsonDocument.Parse(prefixed).RootElement.GetProperty("id").GetString());
        Assert.Equal(OutputText(plain), OutputText(prefixed));
    }

    [Fact(DisplayName = "A responses request behind a deployment segment is answered")]
    public async Task A_responses_request_behind_a_deployment_segment_is_answered()
    {
        using var factory = Factory("fake");

        var (plainStatus, plain) = await PostResponsesAsync(factory, ResponsesBody());
        var (status, body) = await PostResponsesToAsync(
            factory,
            "/openai/deployments/my-deployment/responses?api-version=2024-10-21",
            ResponsesBody());

        Assert.Equal(HttpStatusCode.OK, plainStatus);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(OutputText(plain), OutputText(body));
    }

    public void Dispose()
    {
        if (Directory.Exists(_recordings))
        {
            Directory.Delete(_recordings, recursive: true);
        }
    }
}
