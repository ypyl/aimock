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
        var content = StructuredContent(doc) ?? FakeContent(LastUserMessage(doc));
        var id = "chatcmpl-" + IdPart(doc);
        var created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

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

    /// <summary>OpenAI chunk events for a streaming request, each prefixed with
    /// "data: " and without the trailing blank line. The id and the reassembled
    /// content match the non-streaming answer for the same request.</summary>
    public static IEnumerable<string> StreamEvents(string requestBody, string fakeModel)
    {
        using var doc = JsonDocument.Parse(requestBody);

        var model = Model(doc, fakeModel);
        var content = StructuredContent(doc) ?? FakeContent(LastUserMessage(doc));
        var id = "chatcmpl-" + IdPart(doc);
        var created = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var includeUsage = doc.RootElement.TryGetProperty("stream_options", out var streamOptions)
            && streamOptions.ValueKind == JsonValueKind.Object
            && streamOptions.TryGetProperty("include_usage", out var include)
            && include.ValueKind == JsonValueKind.True;

        yield return Chunk(id, created, model, new { role = "assistant", content = "" }, finishReason: null);

        foreach (var piece in ContentPieces(content))
        {
            yield return Chunk(id, created, model, new { content = piece }, finishReason: null);
        }

        yield return Chunk(id, created, model, new { }, "stop");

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
