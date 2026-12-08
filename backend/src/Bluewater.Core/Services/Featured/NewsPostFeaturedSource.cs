using Bluewater.Core.Dto.Featured;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Featured;
using Bluewater.Domain.Models.Groups;
using Bluewater.Domain.Models.News;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Featured;

/// <summary>
/// News posts can be pinned, but are never picked automatically: the homepage already lists the latest news
/// next to the featured block. Visibility mirrors NewsService (members-only posts need NewsView).
/// </summary>
public class NewsPostFeaturedSource : IFeaturedContentSource
{
    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;

    public NewsPostFeaturedSource(BluewaterContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public FeaturedContentType Type => FeaturedContentType.NewsPost;

    public async Task<IReadOnlyDictionary<Guid, FeaturedItemDto>> ResolveAsync(IReadOnlyCollection<Guid> ids)
    {
        var rows = await Visible(_db.NewsPosts)
            .Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, x.Title, x.ShortText, x.CreatedAt })
            .ToListAsync();

        return rows.ToDictionary(
            x => x.Id,
            x => new FeaturedItemDto(null, Type, x.Id, x.Title, FeaturedText.Summarize(x.ShortText), $"/news/{x.Id}", null,
                DateOnly.FromDateTime(x.CreatedAt)));
    }

    public Task<IReadOnlyList<FeaturedItemDto>> GetLatestAsync() =>
        Task.FromResult<IReadOnlyList<FeaturedItemDto>>([]);

    public async Task<IReadOnlyDictionary<Guid, string>> GetTitlesAsync(IReadOnlyCollection<Guid> ids) =>
        await _db.NewsPosts.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Title);

    private IQueryable<NewsPost> Visible(IQueryable<NewsPost> query) =>
        _currentUser.HasPermission(BluePermission.NewsView) ? query : query.Where(x => !x.MembersOnly);
}
