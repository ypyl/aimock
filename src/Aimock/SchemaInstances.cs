using System.Text.Json;
using System.Text.Json.Nodes;

namespace Aimock;

/// <summary>Builds a minimal JSON instance that conforms to a JSON Schema subset.
/// Values are fixed, so the same schema always yields the same bytes.</summary>
internal static class SchemaInstances
{
    /// <summary>shortcut: combinator keywords (anyOf, oneOf, allOf) take the first
    /// branch and unrecognized keywords get a permissive value; upgrade when a
    /// test needs a combinator-heavy schema.</summary>
    internal static string Build(JsonElement schema)
    {
        var node = Node(schema, schema, [], propertyName: null);
        return node?.ToJsonString() ?? "{}";
    }

    private static JsonNode? Node(
        JsonElement root, JsonElement schema, HashSet<string> activeRefs, string? propertyName)
    {
        if (schema.ValueKind != JsonValueKind.Object)
        {
            return Fallback(propertyName);
        }

        if (schema.TryGetProperty("const", out var constValue))
        {
            return JsonNode.Parse(constValue.GetRawText());
        }

        if (schema.TryGetProperty("enum", out var enumValues)
            && enumValues.ValueKind == JsonValueKind.Array)
        {
            foreach (var value in enumValues.EnumerateArray())
            {
                return JsonNode.Parse(value.GetRawText());
            }
        }

        if (schema.TryGetProperty("$ref", out var refValue)
            && refValue.ValueKind == JsonValueKind.String
            && refValue.GetString() is { } reference)
        {
            if (!activeRefs.Add(reference))
            {
                return Fallback(propertyName); // a definition that points back at itself
            }

            var referenced = Resolve(root, reference) is { } target
                ? Node(root, target, activeRefs, propertyName)
                : null;
            activeRefs.Remove(reference);
            return referenced ?? Fallback(propertyName);
        }

        var type = schema.TryGetProperty("type", out var typeValue)
            && typeValue.ValueKind == JsonValueKind.String
                ? typeValue.GetString()
                : null;

        if (type == "object" || (type is null && schema.TryGetProperty("properties", out _)))
        {
            return ObjectNode(root, schema, activeRefs);
        }

        if (type == "array" || (type is null && schema.TryGetProperty("items", out _)))
        {
            return ArrayNode(root, schema, activeRefs);
        }

        return type switch
        {
            "string" => propertyName ?? "",
            "integer" or "number" => 0,
            "boolean" => false,
            "null" => null,
            _ => FirstBranch(root, schema, activeRefs, propertyName) ?? Fallback(propertyName),
        };
    }

    private static JsonObject ObjectNode(JsonElement root, JsonElement schema, HashSet<string> activeRefs)
    {
        var instance = new JsonObject();
        if (!schema.TryGetProperty("required", out var required)
            || required.ValueKind != JsonValueKind.Array)
        {
            return instance;
        }

        schema.TryGetProperty("properties", out var properties);
        foreach (var requiredName in required.EnumerateArray())
        {
            if (requiredName.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var name = requiredName.GetString()!;
            instance[name] = properties.ValueKind == JsonValueKind.Object
                && properties.TryGetProperty(name, out var propertySchema)
                ? Node(root, propertySchema, activeRefs, name) ?? Fallback(name)
                : name; // required with no subschema: any value is valid, so use the name
        }

        return instance;
    }

    private static JsonArray ArrayNode(JsonElement root, JsonElement schema, HashSet<string> activeRefs)
    {
        var instance = new JsonArray();
        if (schema.TryGetProperty("items", out var items)
            && items.ValueKind == JsonValueKind.Object
            && Node(root, items, activeRefs, propertyName: null) is { } item)
        {
            instance.Add(item);
        }

        return instance;
    }

    private static JsonNode? FirstBranch(
        JsonElement root, JsonElement schema, HashSet<string> activeRefs, string? propertyName)
    {
        foreach (var keyword in new[] { "anyOf", "oneOf", "allOf" })
        {
            if (schema.TryGetProperty(keyword, out var branches)
                && branches.ValueKind == JsonValueKind.Array)
            {
                foreach (var branch in branches.EnumerateArray())
                {
                    return Node(root, branch, activeRefs, propertyName);
                }
            }
        }

        return null;
    }

    private static JsonElement? Resolve(JsonElement root, string reference)
    {
        var parts = reference.Split('/');
        if (parts.Length != 3 || parts[0] != "#")
        {
            return null;
        }

        return root.TryGetProperty(parts[1], out var definitions)
            && definitions.ValueKind == JsonValueKind.Object
            && definitions.TryGetProperty(parts[2], out var target)
            && target.ValueKind == JsonValueKind.Object
                ? target
                : null;
    }

    private static JsonNode Fallback(string? propertyName) => propertyName ?? "";
}
