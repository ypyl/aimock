using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Aimock.Tests;

public sealed class ChatCompletionsTests : IDisposable
{
    private readonly string _recordings =
        Path.Combine(Path.GetTempPath(), "aimock-tests-" + Guid.NewGuid().ToString("N"));

    private static readonly string RequestBody = JsonSerializer.Serialize(new
    {
        model = "gpt-4o-mini",
        messages = new object[]
        {
            new { role = "system", content = "You are terse." },
            new { role = "user", content = "hello from the test" },
        },
    });

    private WebApplicationFactory<Program> Factory(
        string mode, FakeUpstreamHandler? upstream = null, string? apiKey = "test-key",
        string? sessionHeader = null)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Aimock:Mode", mode);
            b.UseSetting("Aimock:RecordingsPath", _recordings);
            b.UseSetting("Aimock:UpstreamApiKey", apiKey);
            if (sessionHeader is not null)
            {
                b.UseSetting("Aimock:UpstreamHeaders:x-opencode-session", sessionHeader);
            }
            if (upstream is not null)
            {
                b.ConfigureTestServices(services =>
                    services.AddHttpClient("upstream")
                        .AddHttpMessageHandler(_ => upstream));
            }
        });
        return factory;
    }

    private static async Task<(HttpStatusCode Status, string Body)> PostChatAsync(
        WebApplicationFactory<Program> factory, string body)
    {
        var response = await factory.CreateClient().PostAsync(
            "/v1/chat/completions",
            new StringContent(body, Encoding.UTF8, "application/json"));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Fake_mode_returns_a_chat_completion_echoing_the_last_user_message()
    {
        using var factory = Factory("fake");

        var (status, body) = await PostChatAsync(factory, RequestBody);

        Assert.Equal(HttpStatusCode.OK, status);
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.Equal("chat.completion", root.GetProperty("object").GetString());
        Assert.Equal("gpt-4o-mini", root.GetProperty("model").GetString());
        var content = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        Assert.Contains("hello from the test", content);
    }

    [Fact]
    public async Task Fake_mode_is_deterministic_for_the_same_request()
    {
        using var factory = Factory("fake");

        var (_, first) = await PostChatAsync(factory, RequestBody);
        var (_, second) = await PostChatAsync(factory, RequestBody);

        var firstId = JsonDocument.Parse(first).RootElement.GetProperty("id").GetString();
        var secondId = JsonDocument.Parse(second).RootElement.GetProperty("id").GetString();
        Assert.Equal(firstId, secondId);
    }

    [Fact]
    public async Task Streaming_requests_are_rejected()
    {
        using var factory = Factory("fake");
        var streaming = JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            messages = new[] { new { role = "user", content = "hi" } },
            stream = true,
        });

        var (status, _) = await PostChatAsync(factory, streaming);

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task Replay_without_a_recording_returns_404()
    {
        using var factory = Factory("replay");

        var (status, body) = await PostChatAsync(factory, RequestBody);

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Contains("aimock_replay_miss", body);
    }

    [Fact]
    public async Task Record_saves_the_upstream_response_and_replay_returns_it()
    {
        const string canned = """{"choices":[{"message":{"role":"assistant","content":"recorded!"}}]}""";
        using var upstream = new FakeUpstreamHandler(canned);

        using (var recorder = Factory("record", upstream))
        {
            var (status, body) = await PostChatAsync(recorder, RequestBody);
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(canned, body);
        }

        Assert.Single(Directory.GetFiles(_recordings, "*.json"));

        // Replay works with the stub gone: no upstream is registered for this factory.
        using var replayer = Factory("replay");
        var (replayStatus, replayBody) = await PostChatAsync(replayer, RequestBody);
        Assert.Equal(HttpStatusCode.OK, replayStatus);
        Assert.Equal(canned, replayBody);
    }

    [Fact]
    public async Task Record_uses_the_configured_api_key_upstream()
    {
        using var upstream = new FakeUpstreamHandler("{}");
        using var recorder = Factory("record", upstream, apiKey: "secret-key");

        await PostChatAsync(recorder, RequestBody);

        Assert.Equal("Bearer secret-key", upstream.LastRequest?.Headers.Authorization?.ToString());
    }

    [Fact]
    public async Task Record_adds_configured_upstream_headers()
    {
        using var upstream = new FakeUpstreamHandler("{}");
        using var recorder = Factory("record", upstream, sessionHeader: "sess-123");

        await PostChatAsync(recorder, RequestBody);

        Assert.Equal("sess-123", upstream.LastRequest?.Headers.GetValues("x-opencode-session")?.Single());
    }

    [Fact]
    public async Task Models_endpoint_lists_the_fake_model()
    {
        using var factory = Factory("fake");

        var response = await factory.CreateClient().GetAsync("/v1/models");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("list", JsonDocument.Parse(body).RootElement.GetProperty("object").GetString());
    }

    public void Dispose()
    {
        if (Directory.Exists(_recordings))
        {
            Directory.Delete(_recordings, recursive: true);
        }
    }
}
