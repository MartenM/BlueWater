using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Content.Components;
using Bluewater.Domain.Models.Content;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Content;

/// <summary>
/// Whitelist validator for TipTap page documents. Unknown node types and marks are rejected;
/// unknown attributes (e.g. TipTap extension defaults) are dropped. Returns the normalized document,
/// which is what gets stored — so stored content only ever holds known nodes, marks and attributes.
/// The frontend renders this JSON with its own components (no raw HTML), so no HTML sanitizing is needed.
/// </summary>
public partial class PageContentValidator
{
    public const int MaxJsonLength = 1_000_000;
    public const int MaxDiscounts = 100;
    private const int MaxDepth = 32;

    private static readonly HashSet<string> BlockTypes =
    [
        "paragraph", "heading", "bulletList", "orderedList", "blockquote", "horizontalRule",
        "pageImage", "pageFile", "youtube", "discountList", "component",
    ];

    private static readonly HashSet<string> InlineTypes = ["text", "hardBreak"];
    private static readonly HashSet<string> ImageAligns = ["left", "center", "right", "full"];
    private static readonly HashSet<string> SimpleMarks = ["bold", "italic", "strike", "code"];

    [GeneratedRegex(@"^[\w-]{11}$")]
    private static partial Regex YouTubeIdRegex();

    private readonly BluewaterContext _db;
    private readonly PageComponentRegistry _components;

    public PageContentValidator(BluewaterContext db, PageComponentRegistry components)
    {
        _db = db;
        _components = components;
    }

    /// <summary>Validates <paramref name="json"/> for the page <paramref name="nodeId"/> and returns the normalized JSON.</summary>
    public async Task<string> ValidateAsync(Guid nodeId, string json)
    {
        if (json.Length > MaxJsonLength)
            throw Invalid("De pagina is te groot.");

        JsonObject? root;
        try
        {
            root = JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            throw Invalid("De inhoud is geen geldig document.");
        }

        if (root == null || PageDocument.TypeOf(root) != "doc")
            throw Invalid("De inhoud moet een document zijn.");

        var state = new State();
        var normalized = new JsonObject
        {
            ["type"] = "doc",
            ["content"] = NormalizeChildren(root, BlockTypes, state, 1),
        };

        await CheckAssetsAsync(nodeId, state);

        foreach (var (node, name, settings) in state.Components)
        {
            var component = _components.Find(name) ?? throw Invalid($"Onbekend component '{name}'.");
            node["attrs"] = new JsonObject
            {
                ["name"] = name,
                ["settings"] = await component.NormalizeSettingsAsync(settings),
            };
        }

        return normalized.ToJsonString();
    }

    private JsonArray NormalizeChildren(JsonObject parent, HashSet<string> allowed, State state, int depth)
    {
        var result = new JsonArray();
        if (parent["content"] is null) return result;
        if (parent["content"] is not JsonArray children)
            throw Invalid("Ongeldige inhoud.");

        foreach (var child in children)
        {
            if (child is not JsonObject obj) throw Invalid("Ongeldige inhoud.");
            var type = PageDocument.TypeOf(obj);
            if (type == null || !allowed.Contains(type))
                throw Invalid($"Element '{type ?? "?"}' is hier niet toegestaan.");
            result.Add(NormalizeNode(obj, type, state, depth + 1));
        }

        return result;
    }

    private JsonObject NormalizeNode(JsonObject node, string type, State state, int depth)
    {
        if (depth > MaxDepth) throw Invalid("De inhoud is te diep genest.");

        var result = new JsonObject { ["type"] = type };
        switch (type)
        {
            case "paragraph":
                result["content"] = NormalizeChildren(node, InlineTypes, state, depth);
                break;

            case "heading":
                var level = ReadInt(node, "level");
                if (level is not (2 or 3 or 4)) throw Invalid("Koppen moeten niveau 2, 3 of 4 hebben.");
                result["attrs"] = new JsonObject { ["level"] = level };
                result["content"] = NormalizeChildren(node, InlineTypes, state, depth);
                break;

            case "bulletList":
                result["content"] = NormalizeChildren(node, ["listItem"], state, depth);
                break;

            case "orderedList":
                result["attrs"] = new JsonObject { ["start"] = Math.Max(1, ReadInt(node, "start") ?? 1) };
                result["content"] = NormalizeChildren(node, ["listItem"], state, depth);
                break;

            case "listItem":
            case "blockquote":
                result["content"] = NormalizeChildren(node, BlockTypes, state, depth);
                break;

            case "horizontalRule":
            case "hardBreak":
                break;

            case "text":
                var text = ReadString(node, "text", fromAttrs: false);
                if (string.IsNullOrEmpty(text)) throw Invalid("Lege tekst is niet toegestaan.");
                result["text"] = text;
                var marks = NormalizeMarks(node);
                if (marks.Count > 0) result["marks"] = marks;
                break;

            case "pageImage":
                var align = ReadString(node, "align") ?? "center";
                if (!ImageAligns.Contains(align)) throw Invalid($"Ongeldige uitlijning '{align}'.");
                result["attrs"] = new JsonObject
                {
                    ["assetId"] = ReadAsset(node, PageAssetKind.Image, state).ToString(),
                    ["caption"] = Limit(ReadString(node, "caption"), 500),
                    ["align"] = align,
                };
                break;

            case "pageFile":
                result["attrs"] = new JsonObject
                {
                    ["assetId"] = ReadAsset(node, PageAssetKind.Document, state).ToString(),
                    ["label"] = Limit(ReadString(node, "label"), 200),
                };
                break;

            case "youtube":
                var videoId = ReadString(node, "videoId");
                if (videoId == null || !YouTubeIdRegex().IsMatch(videoId))
                    throw Invalid("Ongeldige YouTube-video.");
                result["attrs"] = new JsonObject { ["videoId"] = videoId };
                break;

            case "discountList":
                result["attrs"] = new JsonObject { ["items"] = NormalizeDiscounts(node, state) };
                break;

            case "component":
                var name = ReadString(node, "name");
                if (string.IsNullOrEmpty(name)) throw Invalid("Component zonder naam.");
                var settings = (node["attrs"] as JsonObject)?["settings"] as JsonObject;
                // Settings are normalized after the walk (needs async DB lookups).
                state.Components.Add((result, name, settings?.DeepClone().AsObject() ?? new JsonObject()));
                break;
        }

        return result;
    }

    /// <summary>Discounts live entirely in the page content; their banners are ordinary page assets.</summary>
    private static JsonArray NormalizeDiscounts(JsonObject node, State state)
    {
        if ((node["attrs"] as JsonObject)?["items"] is not JsonArray items) throw Invalid("Ongeldige kortingenlijst.");
        if (items.Count > MaxDiscounts) throw Invalid($"Een lijst kan maximaal {MaxDiscounts} kortingen bevatten.");

        var result = new JsonArray();
        foreach (var item in items)
        {
            if (item is not JsonObject obj) throw Invalid("Ongeldige korting.");
            result.Add(new JsonObject
            {
                ["title"] = Limit(ReadString(obj, "title", fromAttrs: false)?.Trim(), 200) ?? throw Invalid("Een korting heeft een titel nodig."),
                ["description"] = Limit(ReadString(obj, "description", fromAttrs: false)?.Trim(), 2000) ?? throw Invalid("Een korting heeft een beschrijving nodig."),
                ["assetId"] = ReadAsset(obj, PageAssetKind.Image, state, fromAttrs: false).ToString(),
            });
        }

        return result;
    }

    private static JsonArray NormalizeMarks(JsonObject node)
    {
        var result = new JsonArray();
        if (node["marks"] is null) return result;
        if (node["marks"] is not JsonArray marks) throw Invalid("Ongeldige opmaak.");

        foreach (var mark in marks)
        {
            if (mark is not JsonObject obj) throw Invalid("Ongeldige opmaak.");
            var type = PageDocument.TypeOf(obj);
            if (type != null && SimpleMarks.Contains(type))
            {
                result.Add(new JsonObject { ["type"] = type });
            }
            else if (type == "link")
            {
                var href = ReadString(obj, "href");
                if (!IsSafeHref(href)) throw Invalid($"Ongeldige link '{href}'.");
                result.Add(new JsonObject { ["type"] = "link", ["attrs"] = new JsonObject { ["href"] = href } });
            }
            else
            {
                throw Invalid($"Opmaak '{type ?? "?"}' is niet toegestaan.");
            }
        }

        return result;
    }

    /// <summary>http(s) and mailto absolute URLs, or site-relative paths ("/agenda", not "//evil.com").</summary>
    public static bool IsSafeHref(string? href)
    {
        if (string.IsNullOrWhiteSpace(href) || href.Length > 2000) return false;
        if (href.StartsWith('/')) return !href.StartsWith("//") && !href.StartsWith("/\\");

        return Uri.TryCreate(href, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeMailto);
    }

    private static Guid ReadAsset(JsonObject node, PageAssetKind kind, State state, bool fromAttrs = true)
    {
        var raw = ReadString(node, "assetId", fromAttrs);
        if (!Guid.TryParse(raw, out var id)) throw Invalid("Bestand ontbreekt.");
        state.Assets.Add((id, kind));
        return id;
    }

    private async Task CheckAssetsAsync(Guid nodeId, State state)
    {
        if (state.Assets.Count == 0) return;

        var ids = state.Assets.Select(a => a.Id).Distinct().ToList();
        var kinds = await _db.PageAssets
            .Where(a => ids.Contains(a.Id) && a.ContentNodeId == nodeId)
            .ToDictionaryAsync(a => a.Id, a => a.Kind);

        foreach (var (id, kind) in state.Assets)
        {
            if (!kinds.TryGetValue(id, out var actual) || actual != kind)
                throw Invalid("Een afbeelding of bestand hoort niet bij deze pagina.");
        }
    }

    private static string? ReadString(JsonObject node, string key, bool fromAttrs = true)
    {
        var source = fromAttrs ? node["attrs"] as JsonObject : node;
        return source?[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    }

    private static int? ReadInt(JsonObject node, string key) =>
        (node["attrs"] as JsonObject)?[key] is JsonValue v && v.TryGetValue<int>(out var i) ? i : null;

    private static string? Limit(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (value.Length > max) throw Invalid($"Tekst is te lang (maximaal {max} tekens).");
        return value;
    }

    private static BlueValidationException Invalid(string reason) => new(reason);

    private sealed class State
    {
        public List<(Guid Id, PageAssetKind Kind)> Assets { get; } = [];
        public List<(JsonObject Node, string Name, JsonObject Settings)> Components { get; } = [];
    }
}
