using Bluewater.Core.Dto.Featured;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Services.Gallery;
using Bluewater.Domain.Models.Featured;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Featured;

/// <summary>
/// Albums follow <see cref="GalleryVisibility"/> (public albums for everyone, members-only albums with
/// GalleryView), but drafts are never featured - not even for gallery managers. The image is the display
/// variant of the album's earliest photo.
/// </summary>
public class PhotoAlbumFeaturedSource : IFeaturedContentSource
{
    private const int LatestCount = 3;

    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;

    public PhotoAlbumFeaturedSource(BluewaterContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public FeaturedContentType Type => FeaturedContentType.PhotoAlbum;

    public async Task<IReadOnlyDictionary<Guid, FeaturedItemDto>> ResolveAsync(IReadOnlyCollection<Guid> ids)
    {
        var rows = await Project(Visible().Where(x => ids.Contains(x.Id))).ToListAsync();
        return rows.ToDictionary(x => x.Id, ToDto);
    }

    public async Task<IReadOnlyList<FeaturedItemDto>> GetLatestAsync()
    {
        var rows = await Project(Visible())
            .Where(x => x.PhotoCount > 0)
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CreatedAt)
            .Take(LatestCount)
            .ToListAsync();

        return rows.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetTitlesAsync(IReadOnlyCollection<Guid> ids) =>
        await _db.PhotoAlbums.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Title);

    private IQueryable<PhotoAlbum> Visible() =>
        _db.PhotoAlbums.VisibleAlbums(_currentUser).Where(x => x.IsPublished);

    private static IQueryable<AlbumRow> Project(IQueryable<PhotoAlbum> query) =>
        query.Select(x => new AlbumRow
        {
            Id = x.Id,
            Title = x.Title,
            Date = x.Date ?? x.Photos
                .Where(p => p.Status == PhotoStatus.Ready)
                .Min(p => p.TakenAt == null ? (DateOnly?)null : DateOnly.FromDateTime(p.TakenAt.Value)),
            PhotoCount = x.Photos.Count(p => p.Status == PhotoStatus.Ready),
            CoverPhotoId = x.Photos
                .Where(p => p.Status == PhotoStatus.Ready)
                .OrderBy(p => p.TakenAt).ThenBy(p => p.Id)
                .Select(p => (Guid?)p.Id)
                .FirstOrDefault(),
            CoverDisplayFileId = x.Photos
                .Where(p => p.Status == PhotoStatus.Ready)
                .OrderBy(p => p.TakenAt).ThenBy(p => p.Id)
                .Select(p => p.DisplayFileId)
                .FirstOrDefault(),
            CreatedAt = x.CreatedAt
        });

    private FeaturedItemDto ToDto(AlbumRow x) =>
        new(null, Type, x.Id, x.Title,
            x.PhotoCount == 1 ? "1 foto" : $"{x.PhotoCount} foto's",
            $"/gallery/{x.Id}",
            x.CoverPhotoId is { } photoId ? $"/api/gallery/photos/{photoId}/display?v={x.CoverDisplayFileId}" : null,
            x.Date);

    private class AlbumRow
    {
        public Guid Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public DateOnly? Date { get; init; }
        public int PhotoCount { get; init; }
        public Guid? CoverPhotoId { get; init; }
        public Guid? CoverDisplayFileId { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
