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
        string? sessionHeader = null, double faultRate = 0, string faultKind = "cycle",
        bool acceptAnyBasePath = true)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Aimock:Mode", mode);
            b.UseSetting("Aimock:RecordingsPath", _recordings);
            b.UseSetting("Aimock:UpstreamApiKey", apiKey);
            b.UseSetting("Aimock:AcceptAnyBasePath", acceptAnyBasePath ? "true" : "false");
            b.UseSetting("Aimock:FaultRate", faultRate.ToString(System.Globalization.CultureInfo.InvariantCulture));
            b.UseSetting("Aimock:FaultKind", faultKind);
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
        WebApplicationFactory<Program> factory, string body) =>
        await PostChatToAsync(factory, "/v1/chat/completions", body);

    private static async Task<(HttpStatusCode Status, string Body)> PostChatToAsync(
        WebApplicationFactory<Program> factory, string path, string body)
    {
        var response = await factory.CreateClient().PostAsync(
            path,
            new StringContent(body, Encoding.UTF8, "application/json"));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Fact(DisplayName = "A chat completion under a gateway prefix is answered")]
    public async Task A_chat_completion_under_a_gateway_prefix_is_answered()
    {
        using var factory = Factory("fake");

        var (plainStatus, plain) = await PostChatAsync(factory, RequestBody);
        var (prefixedStatus, prefixed) =
            await PostChatToAsync(factory, "/openai/development/v1/chat/completions", RequestBody);

        Assert.Equal(HttpStatusCode.OK, plainStatus);
        Assert.Equal(HttpStatusCode.OK, prefixedStatus);
        var plainRoot = JsonDocument.Parse(plain).RootElement;
        var prefixedRoot = JsonDocument.Parse(prefixed).RootElement;
        Assert.Equal(plainRoot.GetProperty("id").GetString(), prefixedRoot.GetProperty("id").GetString());
        Assert.Equal(
            plainRoot.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString(),
            prefixedRoot.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString());
    }

    [Fact(DisplayName = "A chat completion behind a deployment segment is answered")]
    public async Task A_chat_completion_behind_a_deployment_segment_is_answered()
    {
        using var factory = Factory("fake");

        var (plainStatus, plain) = await PostChatAsync(factory, RequestBody);
        var (status, body) = await PostChatToAsync(
            factory,
            "/openai/deployments/my-deployment/chat/completions?api-version=2024-10-21",
            RequestBody);

        Assert.Equal(HttpStatusCode.OK, plainStatus);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(
            JsonDocument.Parse(plain).RootElement.GetProperty("id").GetString(),
            JsonDocument.Parse(body).RootElement.GetProperty("id").GetString());
    }

    [Fact(DisplayName = "A chat request whose path is not a chat completion is not answered")]
    public async Task A_chat_request_whose_path_is_not_a_chat_completion_is_not_answered()
    {
        using var factory = Factory("fake");

        var (status, body) = await PostChatToAsync(factory, "/openai/v1/completions", RequestBody);

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Contains("chat/completions", body);
        Assert.Contains("/responses", body);
    }

    [Fact(DisplayName = "The open match can be turned off")]
    public async Task The_open_match_can_be_turned_off()
    {
        using var factory = Factory("fake", acceptAnyBasePath: false);

        var (prefixedStatus, _) =
            await PostChatToAsync(factory, "/openai/v1/chat/completions", RequestBody);
        var (exactStatus, _) = await PostChatAsync(factory, RequestBody);

        Assert.Equal(HttpStatusCode.NotFound, prefixedStatus);
        Assert.Equal(HttpStatusCode.OK, exactStatus);
    }

    [Fact(DisplayName = "A request without response_format repeats the last user message")]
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

    [Fact(DisplayName = "An identical request returns the same response id")]
    public async Task Fake_mode_is_deterministic_for_the_same_request()
    {
        using var factory = Factory("fake");

        var (_, first) = await PostChatAsync(factory, RequestBody);
        var (_, second) = await PostChatAsync(factory, RequestBody);

        var firstId = JsonDocument.Parse(first).RootElement.GetProperty("id").GetString();
        var secondId = JsonDocument.Parse(second).RootElement.GetProperty("id").GetString();
        Assert.Equal(firstId, secondId);
    }

    private static async Task<JsonElement> AssistantContentAsync(
        WebApplicationFactory<Program> factory, string body)
    {
        var (_, responseBody) = await PostChatAsync(factory, body);
        var content = JsonDocument.Parse(responseBody).RootElement
            .GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        Assert.NotNull(content);
        return JsonDocument.Parse(content!).RootElement;
    }

    [Fact(DisplayName = "A strict json_schema request returns conforming JSON content")]
    public async Task Fake_mode_conforms_to_a_strict_json_schema()
    {
        using var factory = Factory("fake");
        var body = """

            {
              "model": "gpt-4o-mini",
              "messages": [{ "role": "user", "content": "make a calendar event" }],
              "response_format": {
                "type": "json_schema",
                "json_schema": {
                  "name": "calendar_event",
                  "strict": true,
                  "schema": {
                    "type": "object",
                    "additionalProperties": false,
                    "required": ["name", "guest_count", "public", "location"],
                    "properties": {
                      "name": { "type": "string" },
                      "guest_count": { "type": "integer" },
                      "public": { "type": "boolean" },
                      "location": { "$ref": "#/$defs/place" }
                    },
                    "$defs": {
                      "place": {
                        "type": "object",
                        "required": ["city"],
                        "properties": { "city": { "type": "string" } }
                      }
                    }
                  }
                }
              }
            }
            """;

        var content = await AssistantContentAsync(factory, body);

        Assert.Equal("name", content.GetProperty("name").GetString());
        Assert.Equal(0, content.GetProperty("guest_count").GetInt32());
        Assert.False(content.GetProperty("public").GetBoolean());
        Assert.Equal("city", content.GetProperty("location").GetProperty("city").GetString());
        Assert.Equal(4, content.EnumerateObject().Count()); // no extra properties
    }

    [Fact(DisplayName = "Nested objects and arrays in the schema are filled")]
    public async Task Fake_mode_fills_nested_objects_and_arrays()
    {
        using var factory = Factory("fake");
        var body = JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            messages = new[] { new { role = "user", content = "plan a day" } },
            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "day_plan",
                    strict = true,
                    schema = new
                    {
                        type = "object",
                        required = new[] { "events" },
                        properties = new
                        {
                            events = new
                            {
                                type = "array",
                                items = new
                                {
                                    type = "object",
                                    required = new[] { "title", "duration_minutes" },
                                    properties = new
                                    {
                                        title = new { type = "string" },
                                        duration_minutes = new { type = "integer" },
                                    },
                                },
                            },
                        },
                    },
                },
            },
        });

        var content = await AssistantContentAsync(factory, body);

        var events = content.GetProperty("events");
        Assert.Equal(JsonValueKind.Array, events.ValueKind);
        var item = events.EnumerateArray().Single();
        Assert.Equal("title", item.GetProperty("title").GetString());
        Assert.Equal(0, item.GetProperty("duration_minutes").GetInt32());
    }

    [Fact(DisplayName = "An enum property gets a value from the enum")]
    public async Task Fake_mode_picks_an_enum_value()
    {
        using var factory = Factory("fake");
        var body = JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            messages = new[] { new { role = "user", content = "pick a color" } },
            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "color_pick",
                    strict = true,
                    schema = new
                    {
                        type = "object",
                        required = new[] { "color" },
                        properties = new
                        {
                            color = new { type = "string", @enum = new[] { "red", "green", "blue" } },
                        },
                    },
                },
            },
        });

        var content = await AssistantContentAsync(factory, body);

        Assert.Equal("red", content.GetProperty("color").GetString());
    }

    [Fact(DisplayName = "A json_object request returns a JSON object")]
    public async Task Fake_mode_returns_an_object_for_json_object_requests()
    {
        using var factory = Factory("fake");
        var body = JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            messages = new[] { new { role = "user", content = "hello" } },
            response_format = new { type = "json_object" },
        });

        var content = await AssistantContentAsync(factory, body);

        Assert.Equal(JsonValueKind.Object, content.ValueKind);
    }

    private static async Task<(HttpStatusCode Status, string Body, string? ContentType)> PostChatMimeAsync(
        WebApplicationFactory<Program> factory, string body)
    {
        var response = await factory.CreateClient().PostAsync(
            "/v1/chat/completions",
            new StringContent(body, Encoding.UTF8, "application/json"));
        return (response.StatusCode, await response.Content.ReadAsStringAsync(),
            response.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>Parses an SSE body into its data payloads, without the sentinel.</summary>
    private static List<JsonElement> ParseEvents(string body)
    {
        var events = body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("data: [DONE]", events[^1]);
        return events[..^1]
            .Select(e => JsonDocument.Parse(e["data: ".Length..]).RootElement)
            .ToList();
    }

    private static string Reassemble(List<JsonElement> chunks)
    {
        var builder = new StringBuilder();
        foreach (var chunk in chunks)
        {
            var delta = chunk.GetProperty("choices")[0].GetProperty("delta");
            if (delta.TryGetProperty("content", out var piece))
            {
                builder.Append(piece.GetString());
            }
        }

        return builder.ToString();
    }

    private static string StreamingBody(bool includeUsage = false) => JsonSerializer.Serialize(new
    {
        model = "gpt-4o-mini",
        messages = new[] { new { role = "user", content = "hello from the stream test" } },
        stream = true,
        stream_options = includeUsage ? new { include_usage = true } : null,
    });

    [Fact(DisplayName = "A stream request returns chunk events ending in the DONE sentinel")]
    public async Task Fake_mode_streams_chunk_events()
    {
        using var factory = Factory("fake");

        var (status, body, contentType) = await PostChatMimeAsync(factory, StreamingBody());

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("text/event-stream", contentType);
        var chunks = ParseEvents(body);
        Assert.All(chunks, c =>
            Assert.Equal("chat.completion.chunk", c.GetProperty("object").GetString()));
        Assert.Equal("assistant", chunks[0].GetProperty("choices")[0].GetProperty("delta")
            .GetProperty("role").GetString());
        Assert.Equal("stop", chunks[^1].GetProperty("choices")[0].GetProperty("finish_reason").GetString());

        // The reassembled content equals the non-streaming answer for the same conversation.
        var nonStreaming = JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            messages = new[] { new { role = "user", content = "hello from the stream test" } },
        });
        var (_, plainBody, _) = await PostChatMimeAsync(factory, nonStreaming);
        var plainContent = JsonDocument.Parse(plainBody).RootElement
            .GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        Assert.Equal(plainContent, Reassemble(chunks));
    }

    [Fact(DisplayName = "The streaming id matches the non-streaming id")]
    public async Task The_streaming_id_matches_the_plain_id()
    {
        using var factory = Factory("fake");

        var (_, streamBody, _) = await PostChatMimeAsync(factory, StreamingBody());
        var streamId = ParseEvents(streamBody)[0].GetProperty("id").GetString();

        var nonStreaming = JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            messages = new[] { new { role = "user", content = "hello from the stream test" } },
            stream = false,
        });
        var (_, plainBody, _) = await PostChatMimeAsync(factory, nonStreaming);
        var plainId = JsonDocument.Parse(plainBody).RootElement.GetProperty("id").GetString();

        Assert.Equal(plainId, streamId);
    }

    [Fact(DisplayName = "include_usage adds a usage event before the sentinel")]
    public async Task Include_usage_adds_a_usage_event()
    {
        using var factory = Factory("fake");

        var (_, body, _) = await PostChatMimeAsync(factory, StreamingBody(includeUsage: true));

        var chunks = ParseEvents(body);
        var finish = chunks[^2];
        Assert.Equal("stop", finish.GetProperty("choices")[0].GetProperty("finish_reason").GetString());

        var usage = chunks[^1];
        Assert.Equal(0, usage.GetProperty("choices").GetArrayLength());
        Assert.Equal(0, usage.GetProperty("usage").GetProperty("total_tokens").GetInt32());
    }

    [Fact(DisplayName = "A recorded stream replays verbatim")]
    public async Task A_recorded_stream_replays_verbatim()
    {
        const string canned = "data: {\"x\":1}\n\ndata: [DONE]\n\n";
        var streaming = StreamingBody();
        using var upstream = new FakeUpstreamHandler(canned, "text/event-stream");

        using (var recorder = Factory("record", upstream))
        {
            var (status, body, contentType) = await PostChatMimeAsync(recorder, streaming);
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(canned, body);
            Assert.Equal("text/event-stream", contentType);
        }

        using var replayer = Factory("replay");
        var (replayStatus, replayBody, replayContentType) = await PostChatMimeAsync(replayer, streaming);
        Assert.Equal(HttpStatusCode.OK, replayStatus);
        Assert.Equal(canned, replayBody);
        Assert.Equal("text/event-stream", replayContentType);
    }

    [Fact(DisplayName = "A 429 fault carries Retry-After and an OpenAI-shaped body")]
    public async Task A_429_fault_carries_retry_after()
    {
        using var factory = Factory("fake", faultRate: 1.0, faultKind: "429");

        var response = await factory.CreateClient().PostAsync(
            "/v1/chat/completions",
            new StringContent(RequestBody, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("1", response.Headers.GetValues("Retry-After").Single());
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("rate_limit_error", body);
    }

    [Fact(DisplayName = "A 500 fault carries a server-error body")]
    public async Task A_500_fault_carries_a_server_error_body()
    {
        using var factory = Factory("fake", faultRate: 1.0, faultKind: "500");

        var (status, body) = await PostChatAsync(factory, RequestBody);

        Assert.Equal(HttpStatusCode.InternalServerError, status);
        Assert.Contains("server_error", body);
    }

    [Fact(DisplayName = "A malformed fault answers 200 with a body that is not JSON")]
    public async Task A_malformed_fault_answers_a_body_that_is_not_json()
    {
        using var factory = Factory("fake", faultRate: 1.0, faultKind: "malformed");

        var (status, body) = await PostChatAsync(factory, RequestBody);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.ThrowsAny<JsonException>(() => JsonDocument.Parse(body));
    }

    [Fact(DisplayName = "The same request always gets the same fault")]
    public async Task The_same_request_always_gets_the_same_fault()
    {
        using var factory = Factory("fake", faultRate: 1.0, faultKind: "cycle");

        var (firstStatus, firstBody) = await PostChatAsync(factory, RequestBody);
        var (secondStatus, secondBody) = await PostChatAsync(factory, RequestBody);

        Assert.Equal(firstStatus, secondStatus);
        Assert.Equal(firstBody, secondBody);
    }

    [Fact(DisplayName = "Zero rate keeps the normal answer")]
    public async Task Zero_rate_keeps_the_normal_answer()
    {
        using var factory = Factory("fake", faultRate: 0);

        var (status, body) = await PostChatAsync(factory, RequestBody);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(
            "chat.completion",
            JsonDocument.Parse(body).RootElement.GetProperty("object").GetString());
    }

    private static string ToolRequest(bool stream = false) => JsonSerializer.Serialize(new
    {
        model = "gpt-4o-mini",
        messages = new object[] { new { role = "user", content = "what's the weather" } },
        tools = new object[]
        {
            new
            {
                type = "function",
                function = new
                {
                    name = "get_weather",
                    parameters = new
                    {
                        type = "object",
                        required = new[] { "city" },
                        properties = new { city = new { type = "string" } },
                    },
                },
            },
        },
        stream,
    });

    [Fact(DisplayName = "A request with tools gets a tool call for the first tool with schema-conforming arguments")]
    public async Task A_tool_request_gets_a_tool_call_with_conforming_arguments()
    {
        using var factory = Factory("fake");

        var (status, body) = await PostChatAsync(factory, ToolRequest());

        Assert.Equal(HttpStatusCode.OK, status);
        var choice = JsonDocument.Parse(body).RootElement.GetProperty("choices")[0];
        Assert.Equal("tool_calls", choice.GetProperty("finish_reason").GetString());
        var message = choice.GetProperty("message");
        Assert.Equal(JsonValueKind.Null, message.GetProperty("content").ValueKind);
        var toolCall = message.GetProperty("tool_calls")[0];
        Assert.Equal("get_weather", toolCall.GetProperty("function").GetProperty("name").GetString());
        Assert.StartsWith("call-", toolCall.GetProperty("id").GetString());
        var arguments = JsonDocument.Parse(toolCall.GetProperty("function").GetProperty("arguments").GetString()!)
            .RootElement;
        Assert.Equal("city", arguments.GetProperty("city").GetString());
    }

    [Fact(DisplayName = "A streaming request with tools carries the tool call in one event")]
    public async Task A_streaming_tool_request_carries_the_call_in_one_event()
    {
        using var factory = Factory("fake");

        var (_, body, contentType) = await PostChatMimeAsync(factory, ToolRequest(stream: true));

        Assert.Equal("text/event-stream", contentType);
        var chunks = ParseEvents(body);
        var delta = chunks[0].GetProperty("choices")[0].GetProperty("delta");
        var toolCall = delta.GetProperty("tool_calls")[0];
        Assert.Equal("get_weather", toolCall.GetProperty("function").GetProperty("name").GetString());
        var arguments = JsonDocument.Parse(toolCall.GetProperty("function").GetProperty("arguments").GetString()!)
            .RootElement;
        Assert.Equal("city", arguments.GetProperty("city").GetString());
        Assert.Equal(
            "tool_calls",
            chunks[1].GetProperty("choices")[0].GetProperty("finish_reason").GetString());
    }

    [Fact(DisplayName = "The turn after a tool result gets a plain answer")]
    public async Task The_turn_after_a_tool_result_gets_a_plain_answer()
    {
        using var factory = Factory("fake");
        var body = JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            messages = new object[]
            {
                new { role = "user", content = "what's the weather" },
                new
                {
                    role = "assistant",
                    content = (string?)null,
                    tool_calls = new object[]
                    {
                        new
                        {
                            id = "call-1",
                            type = "function",
                            function = new { name = "get_weather", arguments = "{\"city\":\"city\"}" },
                        },
                    },
                },
                new { role = "tool", tool_call_id = "call-1", content = "sunny, 20C" },
            },
            tools = new object[]
            {
                new
                {
                    type = "function",
                    function = new
                    {
                        name = "get_weather",
                        parameters = new
                        {
                            type = "object",
                            required = new[] { "city" },
                            properties = new { city = new { type = "string" } },
                        },
                    },
                },
            },
        });

        var (status, responseBody) = await PostChatAsync(factory, body);

        Assert.Equal(HttpStatusCode.OK, status);
        var choice = JsonDocument.Parse(responseBody).RootElement.GetProperty("choices")[0];
        Assert.Equal("stop", choice.GetProperty("finish_reason").GetString());
        var message = choice.GetProperty("message");
        Assert.False(message.TryGetProperty("tool_calls", out _));
        Assert.Contains("what's the weather", message.GetProperty("content").GetString());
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
