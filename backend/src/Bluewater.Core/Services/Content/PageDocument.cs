using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bluewater.Core.Services.Content;

/// <summary>A component node found in a page document, with its stable per-document key.</summary>
public sealed record PageComponentRef(string Key, string Name, JsonObject Settings);

/// <summary>
/// Read helpers over a stored (already validated) TipTap page document.
/// <para>
/// Component data key convention: every <c>component</c> node gets the key <c>"0"</c>, <c>"1"</c>, …
/// — its 0-based index among all component nodes in depth-first, pre-order document order (the
/// order they appear when reading the page top to bottom). The frontend renderer counts component
/// nodes the same way to look up their data.
/// </para>
/// </summary>
public static class PageDocument
{
    public const string EmptyJson = """{"type":"doc","content":[]}""";

    public static JsonElement ToElement(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    public static JsonObject? ParseObject(string json)
    {
        try
        {
            return JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Component nodes in document order, keyed per the convention above.</summary>
    public static List<PageComponentRef> Components(string json)
    {
        var result = new List<PageComponentRef>();
        var root = ParseObject(json);
        if (root == null) return result;

        foreach (var node in Walk(root).Where(n => TypeOf(n) == "component"))
        {
            var attrs = node["attrs"] as JsonObject;
            var name = attrs?["name"]?.GetValue<string>() ?? string.Empty;
            var settings = attrs?["settings"] as JsonObject ?? new JsonObject();
            result.Add(new PageComponentRef(result.Count.ToString(), name, settings));
        }

        return result;
    }

    /// <summary>Ids of every asset (pageImage / pageFile / discountList banner) referenced by the document.</summary>
    public static HashSet<Guid> AssetIds(string json)
    {
        var ids = new HashSet<Guid>();
        var root = ParseObject(json);
        if (root == null) return ids;

        foreach (var node in Walk(root))
        {
            var attrs = node["attrs"] as JsonObject;
            switch (TypeOf(node))
            {
                case "pageImage" or "pageFile":
                    AddAssetId(attrs);
                    break;
                case "discountList":
                    foreach (var item in attrs?["items"] as JsonArray ?? []) AddAssetId(item as JsonObject);
                    break;
            }
        }

        return ids;

        void AddAssetId(JsonObject? source)
        {
            if (source?["assetId"] is JsonValue v && v.TryGetValue<string>(out var s) && Guid.TryParse(s, out var id))
                ids.Add(id);
        }
    }

    internal static string? TypeOf(JsonObject node) =>
        node["type"] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    /// <summary>Depth-first, pre-order walk over every node object.</summary>
    internal static IEnumerable<JsonObject> Walk(JsonObject root)
    {
        var stack = new Stack<JsonObject>([root]);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            yield return node;

            if (node["content"] is not JsonArray children) continue;
            for (var i = children.Count - 1; i >= 0; i--)
                if (children[i] is JsonObject child) stack.Push(child);
        }
    }
}
