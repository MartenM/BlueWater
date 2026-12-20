using Bluewater.Domain.Models.Clusters;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Context;

namespace Bluewater.Tests.TestSupport;

/// <summary>Fixture helpers shared by the content tree / navigation / seeder tests.</summary>
public static class ContentTestData
{
    public static async Task<ContentNode> AddNodeAsync(
        BluewaterContext db,
        ContentNodeType type,
        string label,
        ContentNode? parent = null,
        string? slug = null,
        ContentVisibility visibility = ContentVisibility.Public,
        bool showInMenu = true,
        string? builtInRouteKey = null,
        string? externalUrl = null,
        int sortOrder = 0,
        IEnumerable<Guid>? viewClusterIds = null,
        IEnumerable<Guid>? editorClusterIds = null,
        string? icon = null)
    {
        var node = new ContentNode
        {
            Id = Guid.NewGuid(),
            ParentId = parent?.Id,
            Type = type,
            MenuLabel = label,
            Slug = type is ContentNodeType.Group or ContentNodeType.Page ? slug ?? label.ToLowerInvariant().Replace(' ', '-') : null,
            SortOrder = sortOrder,
            ShowInMenu = showInMenu,
            Visibility = visibility,
            BuiltInRouteKey = builtInRouteKey,
            ExternalUrl = externalUrl,
            Icon = icon,
        };
        db.ContentNodes.Add(node);

        foreach (var id in viewClusterIds ?? [])
            db.ContentNodeViewClusters.Add(new ContentNodeViewCluster { ContentNodeId = node.Id, MemberClusterId = id });
        foreach (var id in editorClusterIds ?? [])
            db.ContentNodeEditorClusters.Add(new ContentNodeEditorCluster { ContentNodeId = node.Id, MemberClusterId = id });

        await db.SaveChangesAsync();
        return node;
    }

    public static async Task<Guid> CreateClusterAsync(BluewaterContext db)
    {
        var cluster = new MemberCluster { Id = Guid.NewGuid(), Name = $"Cluster-{Guid.NewGuid():N}", Description = "" };
        db.MemberClusters.Add(cluster);
        await db.SaveChangesAsync();
        return cluster.Id;
    }

    /// <summary>Makes <paramref name="userId"/> a current-season member of <paramref name="clusterId"/> via a fresh group.</summary>
    public static async Task AddUserToClusterAsync(BluewaterContext db, Guid userId, Guid clusterId, Guid seasonId)
    {
        var category = new UserGroupCategory { Id = Guid.NewGuid(), Name = $"Cat-{Guid.NewGuid():N}", Description = "" };
        var group = new UserGroup { Id = Guid.NewGuid(), Name = $"Grp-{Guid.NewGuid():N}", Description = "", UserGroupCategoryId = category.Id };
        var instance = new UserGroupInstance { Id = Guid.NewGuid(), UserGroupId = group.Id, SeasonId = seasonId };

        db.UserGroupCategories.Add(category);
        db.UserGroups.Add(group);
        db.UserGroupInstances.Add(instance);
        db.UserGroupInstanceMembers.Add(new UserGroupInstanceMember { UserGroupInstanceId = instance.Id, UserId = userId });
        db.MemberClusterCriteria.Add(new MemberClusterCriterion
        {
            Id = Guid.NewGuid(),
            MemberClusterId = clusterId,
            Type = ClusterCriterionType.Group,
            UserGroupId = group.Id,
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Appends a published revision (next number) with the given TipTap JSON.</summary>
    public static async Task<PageRevision> AddRevisionAsync(BluewaterContext db, Guid nodeId, string contentJson, string title = "Titel")
    {
        var number = db.PageRevisions.Where(r => r.ContentNodeId == nodeId).Select(r => (int?)r.Number).Max() ?? 0;
        var revision = new PageRevision
        {
            Id = Guid.NewGuid(),
            ContentNodeId = nodeId,
            Number = number + 1,
            Title = title,
            ContentJson = contentJson,
            PublishedAt = DateTime.UtcNow,
        };
        db.PageRevisions.Add(revision);
        await db.SaveChangesAsync();
        return revision;
    }

    public static async Task<PageAsset> AddAssetAsync(BluewaterContext db, Guid nodeId, PageAssetKind kind, Guid fileId)
    {
        var asset = new PageAsset
        {
            Id = Guid.NewGuid(),
            ContentNodeId = nodeId,
            Kind = kind,
            FileName = kind == PageAssetKind.Image ? "foto.jpg" : "doc.pdf",
            ContentType = kind == PageAssetKind.Image ? "image/jpeg" : "application/pdf",
            OriginalFileId = fileId,
            DisplayFileId = kind == PageAssetKind.Image ? fileId : null,
            ThumbnailFileId = kind == PageAssetKind.Image ? fileId : null,
            Status = PageAssetStatus.Ready,
        };
        db.PageAssets.Add(asset);
        await db.SaveChangesAsync();
        return asset;
    }

    /// <summary>A doc with one paragraph per text.</summary>
    public static string Doc(params string[] paragraphs) =>
        "{\"type\":\"doc\",\"content\":[" +
        string.Join(",", paragraphs.Select(p => "{\"type\":\"paragraph\",\"content\":[{\"type\":\"text\",\"text\":\"" + p + "\"}]}")) +
        "]}";

    /// <summary>A doc consisting of the given raw block JSON fragments.</summary>
    public static string DocOf(params string[] blocks) => "{\"type\":\"doc\",\"content\":[" + string.Join(",", blocks) + "]}";

    public static string ImageBlock(Guid assetId) =>
        "{\"type\":\"pageImage\",\"attrs\":{\"assetId\":\"" + assetId + "\",\"align\":\"center\"}}";

    public static string FileBlock(Guid assetId) =>
        "{\"type\":\"pageFile\",\"attrs\":{\"assetId\":\"" + assetId + "\"}}";

    /// <summary>A discountList with one valid discount per banner asset.</summary>
    public static string DiscountListBlock(params Guid[] assetIds) =>
        "{\"type\":\"discountList\",\"attrs\":{\"items\":[" +
        string.Join(",", assetIds.Select(id => "{\"title\":\"Korting\",\"description\":\"Uitleg\",\"assetId\":\"" + id + "\"}")) +
        "]}}";

    public static string MemberListBlock(Guid groupId, Guid? roleId = null, bool showPhoto = true, bool showRole = true) =>
        "{\"type\":\"component\",\"attrs\":{\"name\":\"memberList\",\"settings\":{\"groupId\":\"" + groupId + "\",\"roleId\":" +
        (roleId == null ? "null" : "\"" + roleId + "\"") + ",\"showPhoto\":" + (showPhoto ? "true" : "false") +
        ",\"showRole\":" + (showRole ? "true" : "false") + "}}}";
}
