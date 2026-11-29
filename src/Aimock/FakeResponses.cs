using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Aimock;

/// <summary>Builds deterministic OpenAI-shaped chat completions. No network involved.</summary>
public static class FakeResponses
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string ChatCompletion(string requestBody, string fakeModel)
    {
        using var doc = JsonDocument.Parse(requestBody);

        var model = doc.RootElement.TryGetProperty("model", out var m)
            && m.ValueKind == JsonValueKind.String
                ? m.GetString()!
                : fakeModel;

        var content = StructuredContent(doc) ?? FakeContent(LastUserMessage(doc));
        var id = "chatcmpl-" + IdPart(requestBody);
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

    private static string IdPart(string requestBody)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(requestBody));
        return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
    }
}
