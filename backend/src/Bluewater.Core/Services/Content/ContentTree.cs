using Bluewater.Domain.Models.Content;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Content;

/// <summary>Read-only snapshot of a live (non-archived) content node.</summary>
public sealed record ContentTreeNode(
    Guid Id,
    Guid? ParentId,
    ContentNodeType Type,
    string MenuLabel,
    string? Slug,
    int SortOrder,
    bool ShowInMenu,
    ContentVisibility Visibility,
    string? BuiltInRouteKey,
    string? ExternalUrl,
    string? Icon,
    IReadOnlySet<Guid> ViewClusterIds,
    IReadOnlySet<Guid> EditorClusterIds,
    bool IsPublished,
    bool HasDraft);

/// <summary>
/// In-memory snapshot of the whole live content tree. The tree is small (a site menu plus its pages),
/// so it's loaded in one query and walked in memory instead of using recursive SQL.
/// Nodes not reachable from a root (shouldn't happen, archiving is per subtree) are dropped.
/// </summary>
public sealed class ContentTree
{
    public const string PagePathPrefix = "/page/";

    private readonly Dictionary<Guid, ContentTreeNode> _byId = new();
    private readonly Dictionary<Guid, List<ContentTreeNode>> _children = new();
    private readonly List<ContentTreeNode> _roots;

    public ContentTree(IEnumerable<ContentTreeNode> nodes)
    {
        var all = nodes.ToList();
        var childLookup = all
            .Where(n => n.ParentId != null)
            .GroupBy(n => n.ParentId!.Value)
            .ToDictionary(g => g.Key, g => Sorted(g));

        _roots = Sorted(all.Where(n => n.ParentId == null));

        // Breadth-first from the roots: only reachable nodes make it in, which also rules out cycles.
        var queue = new Queue<ContentTreeNode>(_roots);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (!_byId.TryAdd(node.Id, node)) continue;

            var kids = childLookup.GetValueOrDefault(node.Id) ?? [];
            _children[node.Id] = kids;
            foreach (var kid in kids) queue.Enqueue(kid);
        }
    }

    public static async Task<ContentTree> LoadAsync(BluewaterContext db)
    {
        var rows = await db.ContentNodes
            .AsNoTracking()
            .Select(n => new
            {
                n.Id, n.ParentId, n.Type, n.MenuLabel, n.Slug, n.SortOrder, n.ShowInMenu, n.Visibility,
                n.BuiltInRouteKey, n.ExternalUrl, n.Icon,
                ViewClusterIds = n.ViewClusters.Select(c => c.MemberClusterId).ToList(),
                EditorClusterIds = n.EditorClusters.Select(c => c.MemberClusterId).ToList(),
                IsPublished = n.Revisions.Any(),
                HasDraft = n.DraftContentJson != null,
            })
            .ToListAsync();

        return new ContentTree(rows.Select(r => new ContentTreeNode(
            r.Id, r.ParentId, r.Type, r.MenuLabel, r.Slug, r.SortOrder, r.ShowInMenu, r.Visibility,
            r.BuiltInRouteKey, r.ExternalUrl, r.Icon,
            r.ViewClusterIds.ToHashSet(), r.EditorClusterIds.ToHashSet(),
            r.IsPublished, r.HasDraft)));
    }

    public IReadOnlyList<ContentTreeNode> Roots => _roots;

    public IEnumerable<ContentTreeNode> All => _byId.Values;

    public ContentTreeNode? Find(Guid id) => _byId.GetValueOrDefault(id);

    public bool Contains(Guid id) => _byId.ContainsKey(id);

    public IReadOnlyList<ContentTreeNode> ChildrenOf(Guid? parentId) =>
        parentId == null ? _roots : _children.GetValueOrDefault(parentId.Value) ?? [];

    /// <summary>The node itself followed by its parent, grandparent, ... up to the root.</summary>
    public IEnumerable<ContentTreeNode> SelfAndAncestors(Guid id)
    {
        var current = Find(id);
        while (current != null)
        {
            yield return current;
            current = current.ParentId == null ? null : Find(current.ParentId.Value);
        }
    }

    /// <summary>The node and every node below it, depth-first.</summary>
    public IEnumerable<ContentTreeNode> SelfAndDescendants(Guid id)
    {
        var node = Find(id);
        if (node == null) yield break;

        var stack = new Stack<ContentTreeNode>([node]);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            yield return current;
            foreach (var child in ChildrenOf(current.Id)) stack.Push(child);
        }
    }

    /// <summary>
    /// Slug path from the root down to this node ("over/bestuur"), without the /page/ prefix.
    /// Null when any node on the way has no slug (only BuiltIn/External nodes, which can't have children).
    /// </summary>
    public string? SlugPath(Guid id)
    {
        var slugs = new List<string>();
        foreach (var node in SelfAndAncestors(id))
        {
            if (string.IsNullOrEmpty(node.Slug)) return null;
            slugs.Add(node.Slug);
        }

        slugs.Reverse();
        return slugs.Count == 0 ? null : string.Join('/', slugs);
    }

    /// <summary>Browsable href of a Page node ("/page/over/bestuur"); null for any other node type.</summary>
    public string? PageHref(Guid id)
    {
        if (Find(id) is not { Type: ContentNodeType.Page }) return null;

        var path = SlugPath(id);
        return path == null ? null : PagePathPrefix + path;
    }

    /// <summary>Href for any node type: page path, registry path, external URL, or null for groups.</summary>
    public string? Href(Guid id)
    {
        var node = Find(id);
        return node?.Type switch
        {
            ContentNodeType.Page => PageHref(id),
            ContentNodeType.BuiltIn => BuiltInRouteRegistry.Find(node.BuiltInRouteKey)?.Path,
            ContentNodeType.External => node.ExternalUrl,
            _ => null,
        };
    }

    /// <summary>Slug paths (without prefix) of every Page node in the subtree rooted at <paramref name="id"/>.</summary>
    public Dictionary<Guid, string> PagePathsInSubtree(Guid id) =>
        SelfAndDescendants(id)
            .Where(n => n.Type == ContentNodeType.Page)
            .Select(n => (n.Id, Path: SlugPath(n.Id)))
            .Where(x => x.Path != null)
            .ToDictionary(x => x.Id, x => x.Path!);

    /// <summary>Finds the node addressed by a slug path ("over/bestuur"), walking Group/Page nodes only.</summary>
    public ContentTreeNode? FindBySlugPath(string path)
    {
        var segments = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0) return null;

        ContentTreeNode? current = null;
        foreach (var segment in segments)
        {
            current = ChildrenOf(current?.Id).FirstOrDefault(n => n.Slug == segment);
            if (current == null) return null;
        }

        return current;
    }

    private static List<ContentTreeNode> Sorted(IEnumerable<ContentTreeNode> nodes) =>
        nodes.OrderBy(n => n.SortOrder).ThenBy(n => n.MenuLabel, StringComparer.Ordinal).ToList();
}
