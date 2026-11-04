using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Groups;

namespace Bluewater.Core.Services.Content;

/// <summary>
/// Answers "may the current caller view / edit this node" against a <see cref="ContentTree"/> snapshot.
/// <list type="bullet">
/// <item>View: the caller must pass the visibility of the node and of every ancestor, so a child is
/// never more visible than its strictest ancestor. Anyone who may edit a node may also view it.</item>
/// <item>Edit: PagesManage, or membership of an editor cluster set on the node or any ancestor.</item>
/// </list>
/// </summary>
public sealed class ContentAccessContext
{
    private readonly Func<BluePermission, bool> _hasPermission;

    public ContentAccessContext(
        ContentTree tree,
        bool isAuthenticated,
        Func<BluePermission, bool> hasPermission,
        IReadOnlySet<Guid> clusterIds)
    {
        Tree = tree;
        IsAuthenticated = isAuthenticated;
        _hasPermission = hasPermission;
        ClusterIds = clusterIds;
        IsManager = isAuthenticated && hasPermission(BluePermission.PagesManage);
    }

    public ContentTree Tree { get; }
    public bool IsAuthenticated { get; }
    public bool IsManager { get; }
    public IReadOnlySet<Guid> ClusterIds { get; }

    public bool CanView(Guid nodeId)
    {
        if (!Tree.Contains(nodeId)) return false;
        if (CanEdit(nodeId)) return true;

        return Tree.SelfAndAncestors(nodeId).All(PassesVisibility);
    }

    public bool CanEdit(Guid nodeId)
    {
        if (!Tree.Contains(nodeId)) return false;
        if (IsManager) return true;
        if (!IsAuthenticated) return false;

        return Tree.SelfAndAncestors(nodeId).Any(n => n.EditorClusterIds.Overlaps(ClusterIds));
    }

    /// <summary>Whether the caller meets a built-in route's own login/permission requirement.</summary>
    public bool CanOpen(BuiltInRoute route)
    {
        if (route.AnyOfPermissions.Length > 0)
            return IsAuthenticated && route.AnyOfPermissions.Any(_hasPermission);

        return !route.RequiresLogin || IsAuthenticated;
    }

    private bool PassesVisibility(ContentTreeNode node) => node.Visibility switch
    {
        ContentVisibility.Public => true,
        ContentVisibility.Members => IsAuthenticated,
        ContentVisibility.Restricted => IsAuthenticated && node.ViewClusterIds.Overlaps(ClusterIds),
        _ => false,
    };
}
