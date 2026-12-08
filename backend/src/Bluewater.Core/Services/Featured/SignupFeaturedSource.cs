using Bluewater.Core.Dto.Featured;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Featured;
using Bluewater.Domain.Models.Groups;
using Bluewater.Domain.Models.Signup;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Featured;

/// <summary>
/// Signups are only shown to logged-in callers with SignupView, and only those open to one of the caller's
/// member clusters - the same rule as SignupService.ListForMemberAsync. The carousel shows the newest open ones.
/// </summary>
public class SignupFeaturedSource : IFeaturedContentSource
{
    private const int LatestCount = 2;

    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IMemberClusterService _memberClusters;

    public SignupFeaturedSource(BluewaterContext db, ICurrentUserService currentUser, IMemberClusterService memberClusters)
    {
        _db = db;
        _currentUser = currentUser;
        _memberClusters = memberClusters;
    }

    public FeaturedContentType Type => FeaturedContentType.Signup;

    public async Task<IReadOnlyDictionary<Guid, FeaturedItemDto>> ResolveAsync(IReadOnlyCollection<Guid> ids)
    {
        var query = await VisibleAsync();
        if (query is null)
        {
            return new Dictionary<Guid, FeaturedItemDto>();
        }

        var signups = await query.Where(x => ids.Contains(x.Id)).ToListAsync();
        return signups.ToDictionary(x => x.Id, ToDto);
    }

    public async Task<IReadOnlyList<FeaturedItemDto>> GetLatestAsync()
    {
        var query = await VisibleAsync();
        if (query is null)
        {
            return [];
        }

        var now = DateTime.UtcNow;
        var signups = await query
            .Where(x => x.EndDate == null || x.EndDate > now)
            .OrderByDescending(x => x.CreatedAt)
            .Take(LatestCount)
            .ToListAsync();

        return signups.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetTitlesAsync(IReadOnlyCollection<Guid> ids) =>
        await _db.Signups.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Title);

    /// <summary>The signups the caller may see, or null when they may see none (anonymous or no SignupView).</summary>
    private async Task<IQueryable<Signup>?> VisibleAsync()
    {
        if (_currentUser.Id == Guid.Empty || !_currentUser.HasPermission(BluePermission.SignupView))
        {
            return null;
        }

        var clusterIds = await _memberClusters.GetClusterIdsForUserAsync(_currentUser.Id);
        return _db.Signups.Where(x => x.Clusters.Any(c => clusterIds.Contains(c.MemberClusterId)));
    }

    private FeaturedItemDto ToDto(Signup x) =>
        new(null, Type, x.Id, x.Title, FeaturedText.Summarize(x.Description), $"/signup/{x.Id}", null,
            x.EndDate is { } end ? DateOnly.FromDateTime(end) : null);
}
