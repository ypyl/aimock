using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Aimock;

/// <summary>Builds deterministic OpenAI-shaped chat completions. No network involved.</summary>
public static class FakeResponses
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string ChatCompletion(string requestBody, string fakeModel)
    {
        using var doc = JsonDocument.Parse(requestBody);

        var model = Model(doc, fakeModel);
        var id = "chatcmpl-" + IdPart(doc);
        var created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (ToolCall(doc) is { } call)
        {
            return JsonSerializer.Serialize(new
            {
                id,
                @object = "chat.completion",
                created,
                model,
                choices = new[]
                {
                    new
                    {
                        index = 0,
                        message = new
                        {
                            role = "assistant",
                            content = (string?)null,
                            tool_calls = new[]
                            {
                                new
                                {
                                    id = "call-" + IdPart(doc),
                                    type = "function",
                                    function = new { name = call.Name, arguments = call.Arguments },
                                },
                            },
                        },
                        finish_reason = "tool_calls",
                    },
                },
                usage = new { prompt_tokens = 0, completion_tokens = 0, total_tokens = 0 },
            }, Json);
        }

        var content = StructuredContent(doc) ?? FakeContent(LastUserMessage(doc));

        return JsonSerializer.Serialize(new
        {
            id,
            @object = "chat.completion",
            created,
            model,
            choices = new[]
            {
                new
                {
                    index = 0,
                    message = new { role = "assistant", content },
                    finish_reason = "stop",
                },
            },
            usage = new { prompt_tokens = 0, completion_tokens = 0, total_tokens = 0 },
        }, Json);
    }

    /// <summary>Builds a deterministic OpenAI Responses-shaped completion. No network involved.</summary>
    public static string ResponsesCompletion(string requestBody, string fakeModel)
    {
        using var doc = JsonDocument.Parse(requestBody);

        var model = Model(doc, fakeModel);
        var id = "resp-" + IdPart(doc);
        var createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var text = ResponsesText(doc) ?? FakeContent(LastUserInput(doc));

        return JsonSerializer.Serialize(new
        {
            id,
            @object = "response",
            created_at = createdAt,
            status = "completed",
            model,
            output = new object[]
            {
                new
                {
                    type = "message",
                    id = "msg-" + IdPart(doc),
                    role = "assistant",
                    status = "completed",
                    content = new object[]
                    {
                        new { type = "output_text", text, annotations = Array.Empty<object>() },
                    },
                },
            },
            usage = new { input_tokens = 0, output_tokens = 0, total_tokens = 0 },
        }, Json);
    }

    /// <summary>Text-format JSON for a responses request, or null when the
    /// request wants plain text.</summary>
    internal static string? ResponsesText(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("text", out var text)
            || text.ValueKind != JsonValueKind.Object
            || !text.TryGetProperty("format", out var format)
            || format.ValueKind != JsonValueKind.Object
            || !format.TryGetProperty("type", out var typeValue)
            || typeValue.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        switch (typeValue.GetString())
        {
            case "json_object":
                return "{}";

            case "json_schema":
                return format.TryGetProperty("schema", out var schema)
                    && schema.ValueKind == JsonValueKind.Object
                        ? SchemaInstances.Build(schema)
                        : "{}";

            default:
                return null;
        }
    }

    /// <summary>The last user input of a responses request: a plain string
    /// input, or the last input_text part of the last user message.</summary>
    internal static string? LastUserInput(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("input", out var input))
        {
            return null;
        }

        if (input.ValueKind == JsonValueKind.String)
        {
            return input.GetString();
        }

        if (input.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        string? last = null;
        foreach (var message in input.EnumerateArray())
        {
            if (message.ValueKind != JsonValueKind.Object
                || !message.TryGetProperty("role", out var role)
                || role.GetString() != "user"
                || !message.TryGetProperty("content", out var content)
                || content.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var part in content.EnumerateArray())
            {
                if (part.ValueKind == JsonValueKind.Object
                    && part.TryGetProperty("type", out var type)
                    && type.GetString() == "input_text"
                    && part.TryGetProperty("text", out var text)
                    && text.ValueKind == JsonValueKind.String)
                {
                    last = text.GetString();
                }
            }
        }

        return last;
    }

    /// <summary>OpenAI chunk events for a streaming request, each prefixed with
    /// "data: " and without the trailing blank line. The id and the reassembled
    /// content match the non-streaming answer for the same request.</summary>
    public static IEnumerable<string> StreamEvents(string requestBody, string fakeModel)
    {
        using var doc = JsonDocument.Parse(requestBody);

        var model = Model(doc, fakeModel);
        var id = "chatcmpl-" + IdPart(doc);
        var created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var includeUsage = doc.RootElement.TryGetProperty("stream_options", out var streamOptions)
            && streamOptions.ValueKind == JsonValueKind.Object
            && streamOptions.TryGetProperty("include_usage", out var include)
            && include.ValueKind == JsonValueKind.True;

        if (ToolCall(doc) is { } call)
        {
            yield return "data: " + JsonSerializer.Serialize(new
            {
                id,
                @object = "chat.completion.chunk",
                created,
                model,
                choices = new[]
                {
                    new
                    {
                        index = 0,
                        delta = new
                        {
                            role = "assistant",
                            content = (string?)null,
                            tool_calls = new[]
                            {
                                new
                                {
                                    index = 0,
                                    id = "call-" + IdPart(doc),
                                    type = "function",
                                    function = new { name = call.Name, arguments = call.Arguments },
                                },
                            },
                        },
                        finish_reason = (string?)null,
                    },
                },
            }, Json);
            yield return Chunk(id, created, model, new { }, "tool_calls");
        }
        else
        {
            var content = StructuredContent(doc) ?? FakeContent(LastUserMessage(doc));
            yield return Chunk(id, created, model, new { role = "assistant", content = "" }, finishReason: null);

            foreach (var piece in ContentPieces(content))
            {
                yield return Chunk(id, created, model, new { content = piece }, finishReason: null);
            }

            yield return Chunk(id, created, model, new { }, "stop");
        }

        if (includeUsage)
        {
            yield return "data: " + JsonSerializer.Serialize(new
            {
                id,
                @object = "chat.completion.chunk",
                created,
                model,
                choices = Array.Empty<object>(),
                usage = new { prompt_tokens = 0, completion_tokens = 0, total_tokens = 0 },
            }, Json);
        }

        yield return "data: [DONE]";
    }

    /// <summary>Splits content on spaces so the pieces concatenate back to it exactly.</summary>
    private static IEnumerable<string> ContentPieces(string content)
    {
        var parts = content.Split(' ');
        for (var i = 0; i < parts.Length; i++)
        {
            yield return i == 0 ? parts[i] : " " + parts[i];
        }
    }

    private static string Chunk(
        string id, long created, string model, object delta, string? finishReason) =>
        "data: " + JsonSerializer.Serialize(new
        {
            id,
            @object = "chat.completion.chunk",
            created,
            model,
            choices = new[]
            {
                new { index = 0, delta, finish_reason = finishReason },
            },
        }, Json);

    /// <summary>JSON content for a request that asks for one, or null when the echo answer fits.</summary>
    internal static string? StructuredContent(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("response_format", out var format)
            || format.ValueKind != JsonValueKind.Object
            || !format.TryGetProperty("type", out var typeValue)
            || typeValue.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        switch (typeValue.GetString())
        {
            case "json_object":
                return "{}";

            case "json_schema":
                return format.TryGetProperty("json_schema", out var wrapper)
                    && wrapper.ValueKind == JsonValueKind.Object
                    && wrapper.TryGetProperty("schema", out var schema)
                    && schema.ValueKind == JsonValueKind.Object
                        ? SchemaInstances.Build(schema)
                        : "{}";

            default:
                return null;
        }
    }

    public static string ModelList(string fakeModel) =>
        JsonSerializer.Serialize(new
        {
            @object = "list",
            data = new[] { new { id = fakeModel, @object = "model", owned_by = "aimock" } },
        }, Json);

    /// <summary>The assistant repeats the last user message, so tests can assert on it.</summary>
    internal static string FakeContent(string? lastUserMessage) =>
        lastUserMessage is null
            ? "This is a fake response from aimock."
            : $"This is a fake response from aimock. Last user message: {lastUserMessage}";

    internal static string? LastUserMessage(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("messages", out var messages)
            || messages.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        string? last = null;
        foreach (var message in messages.EnumerateArray())
        {
            if (message.TryGetProperty("role", out var role)
                && role.GetString() == "user"
                && message.TryGetProperty("content", out var content)
                && content.ValueKind == JsonValueKind.String)
            {
                last = content.GetString();
            }
        }

        return last;
    }

    /// <summary>The tool call the fake makes for a tool request: the first
    /// declared function tool with minimal schema-conforming arguments. Null
    /// when the request declares no tool or the turn follows a tool result.</summary>
    internal static (string Name, string Arguments)? ToolCall(JsonDocument doc)
    {
        if (FirstTool(doc) is not { } tool || LastMessageIsToolResult(doc))
        {
            return null;
        }

        var arguments = tool.Parameters is { } parameters
            ? SchemaInstances.Build(parameters)
            : "{}";
        return (tool.Name, arguments);
    }

    /// <summary>The first declared function tool, or null when there is none.</summary>
    internal static (string Name, JsonElement? Parameters)? FirstTool(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("tools", out var tools)
            || tools.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var tool in tools.EnumerateArray())
        {
            if (tool.ValueKind == JsonValueKind.Object
                && tool.TryGetProperty("function", out var function)
                && function.ValueKind == JsonValueKind.Object
                && function.TryGetProperty("name", out var name)
                && name.ValueKind == JsonValueKind.String)
            {
                JsonElement? parameters = function.TryGetProperty("parameters", out var schema)
                    && schema.ValueKind == JsonValueKind.Object
                        ? schema
                        : null;
                return (name.GetString()!, parameters);
            }
        }

        return null;
    }

    /// <summary>True when the conversation ends with a tool result, which is the
    /// loop's signal to answer with plain content instead of another call.</summary>
    internal static bool LastMessageIsToolResult(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("messages", out var messages)
            || messages.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        var last = default(JsonElement);
        foreach (var message in messages.EnumerateArray())
        {
            last = message;
        }

        return last.ValueKind == JsonValueKind.Object
            && last.TryGetProperty("role", out var role)
            && role.ValueKind == JsonValueKind.String
            && role.GetString() == "tool";
    }

    private static string Model(JsonDocument doc, string fallback) =>
        doc.RootElement.TryGetProperty("model", out var m)
            && m.ValueKind == JsonValueKind.String
                ? m.GetString()!
                : fallback;

    /// <summary>The id hashes the request without its transport flags, so the
    /// streaming and non-streaming forms of one conversation share one id.</summary>
    private static string IdPart(JsonDocument doc)
    {
        string canonical;
        if (doc.RootElement.ValueKind == JsonValueKind.Object)
        {
            var node = new JsonObject();
            foreach (var property in doc.RootElement.EnumerateObject())
            {
                if (property.Name is "stream" or "stream_options")
                {
                    continue;
                }

                node[property.Name] = JsonNode.Parse(property.Value.GetRawText());
            }

            canonical = node.ToJsonString();
        }
        else
        {
            canonical = doc.RootElement.GetRawText();
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
    }
}
