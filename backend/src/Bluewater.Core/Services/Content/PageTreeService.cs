using Bluewater.Core.Dto.Content;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Auditing;
using Bluewater.Domain.Models.Content;
using Bluewater.Infra.Context;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Content;

public class PageTreeService : IPageTreeService
{
    public const string EmptyDocumentJson = """{"type":"doc","content":[]}""";
    public static readonly TimeSpan RedirectLifetime = TimeSpan.FromDays(30);

    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<CreateContentNodeRequest> _createValidator;
    private readonly IValidator<UpdateContentNodeSettingsRequest> _updateValidator;
    private readonly IValidator<MoveContentNodeRequest> _moveValidator;

    public PageTreeService(
        BluewaterContext db,
        ICurrentUserService currentUser,
        IValidator<CreateContentNodeRequest> createValidator,
        IValidator<UpdateContentNodeSettingsRequest> updateValidator,
        IValidator<MoveContentNodeRequest> moveValidator)
    {
        _db = db;
        _currentUser = currentUser;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _moveValidator = moveValidator;
    }

    // -------------------------------------------------------------------------
    // Read
    // -------------------------------------------------------------------------

    public async Task<List<ContentNodeAdminDto>> GetTreeAsync()
    {
        var tree = await ContentTree.LoadAsync(_db);
        return tree.Roots.Select(n => ToDto(tree, n)).ToList();
    }

    public List<BuiltInRouteDto> ListBuiltInRoutes() =>
        BuiltInRouteRegistry.All.Select(r => r.ToDto()).ToList();

    // -------------------------------------------------------------------------
    // Create / update / move
    // -------------------------------------------------------------------------

    public async Task<ContentNodeAdminDto> CreateAsync(CreateContentNodeRequest request)
    {
        await _createValidator.ValidateAndThrowAsync(request);

        var tree = await ContentTree.LoadAsync(_db);
        var parent = RequireValidParent(tree, request.ParentId);
        var slug = NormalizeTypeFields(request.Type, request.Slug, request.BuiltInRouteKey, request.ExternalUrl);
        EnsureNotWidening(parent, request.Visibility);
        EnsureSlugAvailable(tree, request.ParentId, slug, exceptNodeId: null);

        var siblings = tree.ChildrenOf(request.ParentId);
        var node = new ContentNode
        {
            Id = Guid.NewGuid(),
            ParentId = request.ParentId,
            Type = request.Type,
            MenuLabel = request.MenuLabel.Trim(),
            Slug = slug,
            SortOrder = siblings.Count == 0 ? 0 : siblings.Max(s => s.SortOrder) + 1,
            ShowInMenu = request.ShowInMenu,
            Visibility = request.Visibility,
            BuiltInRouteKey = request.Type == ContentNodeType.BuiltIn ? request.BuiltInRouteKey : null,
            ExternalUrl = request.Type == ContentNodeType.External ? request.ExternalUrl : null,
            Icon = NormalizeIcon(request.Icon),
        };

        if (node.Type == ContentNodeType.Page)
        {
            // A new page starts as an unpublished, empty draft.
            node.DraftTitle = node.MenuLabel;
            node.DraftContentJson = EmptyDocumentJson;
            node.DraftUpdatedAt = DateTime.UtcNow;
        }

        _db.ContentNodes.Add(node);

        foreach (var clusterId in ViewClustersFor(request.Visibility, request.ViewClusterIds))
            _db.ContentNodeViewClusters.Add(new ContentNodeViewCluster { ContentNodeId = node.Id, MemberClusterId = clusterId });

        foreach (var clusterId in (request.EditorClusterIds ?? []).Distinct())
            _db.ContentNodeEditorClusters.Add(new ContentNodeEditorCluster { ContentNodeId = node.Id, MemberClusterId = clusterId });

        await _db.SaveChangesAsync();

        return await GetNodeDtoAsync(node.Id);
    }

    public async Task<ContentNodeAdminDto> UpdateSettingsAsync(Guid id, UpdateContentNodeSettingsRequest request)
    {
        await _updateValidator.ValidateAndThrowAsync(request);

        var tree = await ContentTree.LoadAsync(_db);
        var current = tree.Find(id) ?? throw NotFound(id);
        var parent = current.ParentId == null ? null : tree.Find(current.ParentId.Value);

        var slug = NormalizeTypeFields(current.Type, request.Slug, request.BuiltInRouteKey, request.ExternalUrl);
        EnsureNotWidening(parent, request.Visibility);
        EnsureSlugAvailable(tree, current.ParentId, slug, exceptNodeId: id);

        var oldPaths = request.CreateRedirect && slug != current.Slug ? tree.PagePathsInSubtree(id) : null;

        var node = await _db.ContentNodes
            .Include(n => n.ViewClusters)
            .Include(n => n.EditorClusters)
            .FirstAsync(n => n.Id == id);

        node.MenuLabel = request.MenuLabel.Trim();
        node.Slug = slug;
        node.ShowInMenu = request.ShowInMenu;
        node.Visibility = request.Visibility;
        node.BuiltInRouteKey = node.Type == ContentNodeType.BuiltIn ? request.BuiltInRouteKey : null;
        node.ExternalUrl = node.Type == ContentNodeType.External ? request.ExternalUrl : null;
        node.Icon = NormalizeIcon(request.Icon);

        SyncClusters(node.ViewClusters, ViewClustersFor(request.Visibility, request.ViewClusterIds),
            c => c.MemberClusterId, clusterId => new ContentNodeViewCluster { ContentNodeId = id, MemberClusterId = clusterId });
        SyncClusters(node.EditorClusters, (request.EditorClusterIds ?? []).Distinct().ToList(),
            c => c.MemberClusterId, clusterId => new ContentNodeEditorCluster { ContentNodeId = id, MemberClusterId = clusterId });

        await _db.SaveChangesAsync();

        if (oldPaths != null)
            await AddRedirectsAsync(id, oldPaths);

        return await GetNodeDtoAsync(id);
    }

    public async Task MoveAsync(Guid id, MoveContentNodeRequest request)
    {
        await _moveValidator.ValidateAndThrowAsync(request);

        var tree = await ContentTree.LoadAsync(_db);
        var current = tree.Find(id) ?? throw NotFound(id);

        if (request.NewParentId != null && tree.SelfAndDescendants(id).Any(n => n.Id == request.NewParentId))
            throw new BlueValidationException("A node can't be moved under itself or one of its descendants.");

        var parentChanged = request.NewParentId != current.ParentId;
        if (parentChanged)
        {
            var newParent = RequireValidParent(tree, request.NewParentId);
            EnsureNotWidening(newParent, current.Visibility);
            EnsureSlugAvailable(tree, request.NewParentId, current.Slug, exceptNodeId: id);
        }

        var oldPaths = request.CreateRedirect && parentChanged ? tree.PagePathsInSubtree(id) : null;

        // Renumber the destination siblings with the moved node inserted at the requested index.
        var ordered = tree.ChildrenOf(request.NewParentId).Where(n => n.Id != id).Select(n => n.Id).ToList();
        ordered.Insert(Math.Min(request.Index, ordered.Count), id);

        var entities = await _db.ContentNodes.Where(n => ordered.Contains(n.Id)).ToDictionaryAsync(n => n.Id);
        for (var i = 0; i < ordered.Count; i++)
        {
            var entity = entities[ordered[i]];
            if (entity.SortOrder != i) entity.SortOrder = i;
        }

        entities[id].ParentId = request.NewParentId;

        await _db.SaveChangesAsync();

        if (oldPaths != null)
            await AddRedirectsAsync(id, oldPaths);
    }

    // -------------------------------------------------------------------------
    // Archive / restore
    // -------------------------------------------------------------------------

    public async Task ArchiveAsync(Guid id)
    {
        var tree = await ContentTree.LoadAsync(_db);
        if (!tree.Contains(id)) throw NotFound(id);

        var ids = tree.SelfAndDescendants(id).Select(n => n.Id).ToList();
        var nodes = await _db.ContentNodes.Where(n => ids.Contains(n.Id)).ToListAsync();

        // Soft-delete by stamping DeletedAt directly rather than via Remove(): the whole subtree goes in
        // one batch, and Remove() on a parent with Restrict-FK children tracked in the same save would
        // trip EF's relationship fix-up before BluewaterContext gets to turn the delete into an update.
        var batchId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        foreach (var node in nodes)
        {
            node.ArchiveBatchId = batchId;
            MarkDeleted(node, now);
        }

        await _db.SaveChangesAsync();
    }

    public async Task<List<ArchivedContentBatchDto>> ListArchivedAsync()
    {
        var archived = await _db.ContentNodes
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(n => n.ArchiveBatchId != null && n.DeletedAt != null)
            .Select(n => new { n.Id, n.ParentId, n.ArchiveBatchId, n.MenuLabel, n.Type, n.DeletedAt, n.DeletedByUserId })
            .ToListAsync();

        if (archived.Count == 0) return [];

        var tree = await ContentTree.LoadAsync(_db);

        var parentIds = archived.Where(n => n.ParentId != null).Select(n => n.ParentId!.Value).Distinct().ToList();
        var parentLabels = await _db.ContentNodes
            .IgnoreQueryFilters()
            .Where(n => parentIds.Contains(n.Id))
            .ToDictionaryAsync(n => n.Id, n => n.MenuLabel);

        var userIds = archived.Where(n => n.DeletedByUserId != null).Select(n => n.DeletedByUserId!.Value).Distinct().ToList();
        var userNames = await _db.Users
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Fullname);

        return archived
            .GroupBy(n => n.ArchiveBatchId!.Value)
            .Select(batch =>
            {
                var batchIds = batch.Select(n => n.Id).ToHashSet();
                var root = batch.First(n => n.ParentId == null || !batchIds.Contains(n.ParentId.Value));

                return new ArchivedContentBatchDto(
                    batch.Key,
                    root.Id,
                    root.MenuLabel,
                    root.Type,
                    batch.Count(),
                    root.DeletedAt!.Value,
                    root.DeletedByUserId,
                    root.DeletedByUserId != null ? userNames.GetValueOrDefault(root.DeletedByUserId.Value) : null,
                    root.ParentId,
                    root.ParentId != null ? parentLabels.GetValueOrDefault(root.ParentId.Value) : null,
                    root.ParentId == null || tree.Contains(root.ParentId.Value));
            })
            .OrderByDescending(b => b.ArchivedAt)
            .ToList();
    }

    public async Task RestoreAsync(Guid batchId, RestoreContentBatchRequest request)
    {
        var nodes = await _db.ContentNodes
            .IgnoreQueryFilters()
            .Where(n => n.ArchiveBatchId == batchId && n.DeletedAt != null)
            .ToListAsync();

        if (nodes.Count == 0)
            throw new BlueNotFoundException($"Archive batch '{batchId}' was not found.");

        var batchIds = nodes.Select(n => n.Id).ToHashSet();
        var root = nodes.First(n => n.ParentId == null || !batchIds.Contains(n.ParentId.Value));

        var tree = await ContentTree.LoadAsync(_db);
        Guid? targetParentId;
        if (request.RestoreToOriginalParent)
        {
            targetParentId = root.ParentId;
            if (targetParentId != null && !tree.Contains(targetParentId.Value))
                throw new BlueValidationException("The original parent is no longer available; choose a new parent.");
        }
        else
        {
            targetParentId = request.NewParentId;
        }

        RequireValidParent(tree, targetParentId);
        EnsureSlugAvailable(tree, targetParentId, root.Slug, exceptNodeId: null);

        var siblings = tree.ChildrenOf(targetParentId);
        root.ParentId = targetParentId;
        root.SortOrder = siblings.Count == 0 ? 0 : siblings.Max(s => s.SortOrder) + 1;

        foreach (var node in nodes)
        {
            node.ArchiveBatchId = null;
            node.DeletedAt = null;
            node.DeletedByUserId = null;
        }

        await _db.SaveChangesAsync();
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static ContentTreeNode? RequireValidParent(ContentTree tree, Guid? parentId)
    {
        if (parentId == null) return null;

        var parent = tree.Find(parentId.Value)
            ?? throw new BlueValidationException($"Parent node '{parentId}' does not exist.");

        if (parent.Type is not (ContentNodeType.Group or ContentNodeType.Page))
            throw new BlueValidationException("Only group and page nodes can have children.");

        return parent;
    }

    /// <summary>Checks the per-type required/forbidden fields and returns the slug to store.</summary>
    private static string? NormalizeTypeFields(ContentNodeType type, string? slug, string? builtInRouteKey, string? externalUrl)
    {
        switch (type)
        {
            case ContentNodeType.Group:
            case ContentNodeType.Page:
                if (string.IsNullOrWhiteSpace(slug))
                    throw new BlueValidationException("Group and page nodes need a slug.");
                return slug;

            case ContentNodeType.BuiltIn:
                if (BuiltInRouteRegistry.Find(builtInRouteKey) == null)
                    throw new BlueValidationException($"Unknown built-in route '{builtInRouteKey}'.");
                return null;

            case ContentNodeType.External:
                if (string.IsNullOrWhiteSpace(externalUrl))
                    throw new BlueValidationException("External link nodes need a URL.");
                return null;

            default:
                throw new BlueValidationException($"Unknown node type '{type}'.");
        }
    }

    /// <summary>A child may be as strict as, or stricter than, its parent; never more open.</summary>
    private static void EnsureNotWidening(ContentTreeNode? parent, ContentVisibility visibility)
    {
        if (parent != null && visibility < parent.Visibility)
            throw new BlueValidationException(
                $"Visibility '{visibility}' is wider than the parent's '{parent.Visibility}'; a child can only narrow visibility.");
    }

    private static void EnsureSlugAvailable(ContentTree tree, Guid? parentId, string? slug, Guid? exceptNodeId)
    {
        if (slug == null) return;

        if (tree.ChildrenOf(parentId).Any(n => n.Id != exceptNodeId && n.Slug == slug))
            throw new BlueValidationException($"Slug '{slug}' is already used by a sibling node.");
    }

    private static List<Guid> ViewClustersFor(ContentVisibility visibility, List<Guid>? ids) =>
        visibility == ContentVisibility.Restricted ? (ids ?? []).Distinct().ToList() : [];

    private void SyncClusters<T>(ICollection<T> existing, List<Guid> desired, Func<T, Guid> clusterId, Func<Guid, T> create)
        where T : class, IAuditableRelation
    {
        foreach (var row in existing.Where(r => !desired.Contains(clusterId(r))).ToList())
            _db.Remove(row);

        var existingIds = existing.Select(clusterId).ToHashSet();
        foreach (var id in desired.Where(id => !existingIds.Contains(id)))
            _db.Add(create(id));
    }

    private void MarkDeleted(ContentNode node, DateTime now)
    {
        node.DeletedAt = now;
        node.DeletedByUserId = _currentUser.Id == Guid.Empty ? null : _currentUser.Id;
    }

    /// <summary>
    /// Writes a temporary redirect from each page's previous path to its node, for pages in the moved /
    /// re-slugged subtree whose path actually changed.
    /// </summary>
    private async Task AddRedirectsAsync(Guid subtreeRootId, Dictionary<Guid, string> oldPaths)
    {
        var tree = await ContentTree.LoadAsync(_db);
        var newPaths = tree.PagePathsInSubtree(subtreeRootId);
        var now = DateTime.UtcNow;

        foreach (var (nodeId, oldPath) in oldPaths)
        {
            if (newPaths.GetValueOrDefault(nodeId) == oldPath) continue;

            _db.PageRedirects.Add(new PageRedirect
            {
                Id = Guid.NewGuid(),
                OldPath = oldPath,
                ContentNodeId = nodeId,
                CreatedAt = now,
                ExpiresAt = now + RedirectLifetime,
            });
        }

        await _db.SaveChangesAsync();
    }

    private async Task<ContentNodeAdminDto> GetNodeDtoAsync(Guid id)
    {
        var tree = await ContentTree.LoadAsync(_db);
        var node = tree.Find(id) ?? throw NotFound(id);
        return ToDto(tree, node);
    }

    private static ContentNodeAdminDto ToDto(ContentTree tree, ContentTreeNode node) => new(
        node.Id,
        node.ParentId,
        node.Type,
        node.MenuLabel,
        node.Slug,
        node.SortOrder,
        node.ShowInMenu,
        node.Visibility,
        node.BuiltInRouteKey,
        node.ExternalUrl,
        node.Icon,
        node.ViewClusterIds.ToList(),
        node.EditorClusterIds.ToList(),
        tree.Href(node.Id),
        node.IsPublished,
        node.HasDraft,
        tree.ChildrenOf(node.Id).Select(c => ToDto(tree, c)).ToList());

    private static string? NormalizeIcon(string? icon) => string.IsNullOrWhiteSpace(icon) ? null : icon.Trim();

    private static BlueNotFoundException NotFound(Guid id) => new($"Content node '{id}' was not found.");
}
