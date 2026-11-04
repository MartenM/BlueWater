using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Content;
using Bluewater.Infra.Context;

namespace Bluewater.Core.Services.Content;

public class ContentAccessService : IContentAccessService
{
    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IMemberClusterService _memberClusters;

    public ContentAccessService(BluewaterContext db, ICurrentUserService currentUser, IMemberClusterService memberClusters)
    {
        _db = db;
        _currentUser = currentUser;
        _memberClusters = memberClusters;
    }

    public async Task<ContentAccessContext> GetContextAsync()
    {
        var tree = await ContentTree.LoadAsync(_db);
        var isAuthenticated = _currentUser.Id != Guid.Empty;

        // Resolving cluster membership costs two queries; skip it when no node references a cluster.
        var needsClusters = isAuthenticated && tree.All.Any(n =>
            (n.Visibility == ContentVisibility.Restricted && n.ViewClusterIds.Count > 0) || n.EditorClusterIds.Count > 0);

        IReadOnlySet<Guid> clusterIds = needsClusters
            ? await _memberClusters.GetClusterIdsForUserAsync(_currentUser.Id)
            : new HashSet<Guid>();

        return new ContentAccessContext(tree, isAuthenticated, _currentUser.HasPermission, clusterIds);
    }
}
