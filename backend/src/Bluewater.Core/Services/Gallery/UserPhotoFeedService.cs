using Bluewater.Core.Dto.Common;
using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Gallery;

/// <summary>
/// A member's "photos of me" feed: Ready photos with an approved tag for that member, filtered by the
/// caller's (not the member's) album visibility.
/// </summary>
public class UserPhotoFeedService : IUserPhotoFeedService
{
    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;

    public UserPhotoFeedService(BluewaterContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<UserPhotosDto> GetAsync(Guid userId, int page, int pageSize)
    {
        await EnsureUserExistsAsync(userId);

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var photos = TaggedPhotos(userId);
        var totalCount = await photos.CountAsync();

        var items = await photos
            .OrderByDescending(x => x.TakenAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToSummary)
            .ToListAsync();

        var coAppearingPeopleCount = await _db.PhotoTags
            .Where(t => t.Status == ModerationStatus.Approved && t.UserId != userId)
            .Where(t => photos.Any(p => p.Id == t.PhotoId))
            .Select(t => t.UserId)
            .Distinct()
            .CountAsync();

        return new UserPhotosDto(
            new PagedResult<PhotoSummaryDto>(items, page, pageSize, totalCount),
            totalCount,
            coAppearingPeopleCount);
    }

    public async Task<RandomUserPhotoDto> GetRandomAsync(Guid userId)
    {
        await EnsureUserExistsAsync(userId);

        var photo = await TaggedPhotos(userId)
            .OrderBy(_ => EF.Functions.Random())
            .Select(ToSummary)
            .FirstOrDefaultAsync();

        return new RandomUserPhotoDto(photo);
    }

    private IQueryable<Photo> TaggedPhotos(Guid userId) =>
        _db.Photos
            .VisiblePhotos(_currentUser)
            .Where(x => x.Status == PhotoStatus.Ready)
            .Where(x => x.Tags.Any(t => t.UserId == userId && t.Status == ModerationStatus.Approved));

    private async Task EnsureUserExistsAsync(Guid userId)
    {
        if (!await _db.Users.AnyAsync(x => x.Id == userId))
        {
            throw new BlueNotFoundException($"User '{userId}' was not found.");
        }
    }

    private static readonly System.Linq.Expressions.Expression<Func<Photo, PhotoSummaryDto>> ToSummary = x =>
        new PhotoSummaryDto(
            x.Id,
            x.AlbumId,
            x.Album.Title,
            x.ThumbnailFileId,
            x.Titles.Where(t => t.Status == ModerationStatus.Approved).Select(t => t.Text).FirstOrDefault(),
            x.TakenAt);
}
