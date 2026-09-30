using Bluewater.Core.Dto.Common;
using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Context;
using FluentValidation;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Gallery;

public class GalleryAlbumService : IGalleryAlbumService
{
    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<UpsertAlbumRequest> _validator;
    private readonly IBackgroundJobClient _backgroundJobClient;

    public GalleryAlbumService(BluewaterContext db, ICurrentUserService currentUser, IValidator<UpsertAlbumRequest> validator, IBackgroundJobClient backgroundJobClient)
    {
        _db = db;
        _currentUser = currentUser;
        _validator = validator;
        _backgroundJobClient = backgroundJobClient;
    }

    public async Task<PagedResult<AlbumSummaryDto>> ListAsync(int page, int pageSize, Guid? agendaItemId = null)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.PhotoAlbums.VisibleAlbums(_currentUser);
        if (agendaItemId is not null)
        {
            query = query.Where(x => x.AgendaItemId == agendaItemId);
        }

        var totalCount = await query.CountAsync();
        var rows = await query
            .Select(x => new
            {
                x.Id,
                x.Title,
                Date = x.Date ?? x.Photos
                    .Where(p => p.Status == PhotoStatus.Ready)
                    .Min(p => p.TakenAt == null ? (DateOnly?)null : DateOnly.FromDateTime(p.TakenAt.Value)),
                PhotoCount = x.Photos.Count(p => p.Status == PhotoStatus.Ready),
                CoverPhotoId = x.Photos
                    .Where(p => p.Status == PhotoStatus.Ready)
                    .OrderBy(_ => EF.Functions.Random())
                    .Select(p => (Guid?)p.Id)
                    .FirstOrDefault(),
                x.IsPublished,
                x.IsPublic,
                // The AgendaItem navigation is null when the item is soft-deleted (query filter), so that
                // is treated as "not linked" even though the FK column still holds its id.
                AgendaItemId = x.AgendaItem != null ? x.AgendaItemId : null,
                AgendaItemTitle = x.AgendaItem != null ? x.AgendaItem.Title : null,
                x.CreatedAt
            })
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Resolved separately: the cover is picked at random, so selecting its thumbnail in the same
        // projection would need a second (independently random) subquery.
        var coverIds = rows.Where(x => x.CoverPhotoId is not null).Select(x => x.CoverPhotoId!.Value).ToList();
        var coverThumbnails = await _db.Photos
            .Where(x => coverIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.ThumbnailFileId);

        var items = rows
            .Select(x => new AlbumSummaryDto(
                x.Id,
                x.Title,
                x.Date,
                x.PhotoCount,
                x.CoverPhotoId,
                x.CoverPhotoId is { } coverId ? coverThumbnails.GetValueOrDefault(coverId) : null,
                x.IsPublished,
                x.IsPublic,
                x.AgendaItemId,
                x.AgendaItemTitle))
            .ToList();

        return new PagedResult<AlbumSummaryDto>(items, page, pageSize, totalCount);
    }

    public async Task<AlbumDto> GetAsync(Guid id)
    {
        var album = await _db.PhotoAlbums.VisibleAlbums(_currentUser)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new BlueNotFoundException($"PhotoAlbum '{id}' was not found.");

        return await ToDtoAsync(album);
    }

    public async Task<AlbumDto> CreateAsync(UpsertAlbumRequest request)
    {
        await _validator.ValidateAndThrowAsync(request);

        var album = new PhotoAlbum
        {
            Id = Guid.NewGuid(),
            Title = request.Title,
            Date = request.Date,
            IsPublic = request.IsPublic,
            AgendaItemId = request.AgendaItemId
        };

        _db.PhotoAlbums.Add(album);
        await _db.SaveChangesAsync();

        return await ToDtoAsync(album);
    }

    public async Task<AlbumDto> UpdateAsync(Guid id, UpsertAlbumRequest request)
    {
        await _validator.ValidateAndThrowAsync(request);
        var album = await Find(id);

        album.Title = request.Title;
        album.Date = request.Date;
        album.IsPublic = request.IsPublic;
        album.AgendaItemId = request.AgendaItemId;

        await _db.SaveChangesAsync();

        return await ToDtoAsync(album);
    }

    public async Task PublishAsync(Guid id)
    {
        var album = await Find(id);
        album.IsPublished = true;
        await _db.SaveChangesAsync();
    }

    public async Task UnpublishAsync(Guid id)
    {
        var album = await Find(id);
        album.IsPublished = false;
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var album = await Find(id);

        // Soft delete only; the album's photos drop out through their query filter and keep their files.
        _db.PhotoAlbums.Remove(album);
        await _db.SaveChangesAsync();
    }

    public async Task ReprocessAsync(Guid id)
    {
        await Find(id);

        var photos = await _db.Photos.Where(x => x.AlbumId == id).ToListAsync();
        foreach (var photo in photos)
        {
            photo.Status = PhotoStatus.Processing;
            photo.FailureReason = null;
        }
        await _db.SaveChangesAsync();

        foreach (var photo in photos)
        {
            _backgroundJobClient.Enqueue<PhotoProcessingJob>(job => job.ExecuteAsync(photo.Id));
        }
    }

    private async Task<PhotoAlbum> Find(Guid id)
    {
        return await _db.PhotoAlbums.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new BlueNotFoundException($"PhotoAlbum '{id}' was not found.");
    }

    private async Task<AlbumDto> ToDtoAsync(PhotoAlbum album)
    {
        var photos = _db.Photos.Where(x => x.AlbumId == album.Id);
        if (!_currentUser.HasPermission(BluePermission.GalleryManage))
        {
            photos = photos.Where(x => x.Status == PhotoStatus.Ready);
        }

        var canSeeMemberContent = GalleryVisibility.CanSeeMemberContent(_currentUser);
        var photoDtos = await photos
            .OrderBy(x => x.TakenAt)
            .ThenBy(x => x.Id)
            .Select(x => new AlbumPhotoDto(
                x.Id,
                x.Status,
                x.FailureReason,
                x.TakenAt,
                x.ViewCount,
                x.ThumbnailFileId,
                x.DisplayFileId,
                canSeeMemberContent
                    ? x.Titles.Where(t => t.Status == ModerationStatus.Approved).Select(t => t.Text).FirstOrDefault()
                    : null))
            .ToListAsync();

        var date = album.Date ?? photoDtos
            .Where(x => x.Status == PhotoStatus.Ready && x.TakenAt is not null)
            .Select(x => (DateOnly?)DateOnly.FromDateTime(x.TakenAt!.Value))
            .Min();

        var agendaItem = album.AgendaItemId is { } agendaItemId
            ? await _db.AgendaItems.AsNoTracking()
                .Where(x => x.Id == agendaItemId)
                .Select(x => new { x.Id, x.Title, x.Date })
                .FirstOrDefaultAsync()
            : null;

        return new AlbumDto(
            album.Id,
            album.Title,
            date,
            album.IsPublished,
            album.IsPublic,
            agendaItem?.Id,
            agendaItem?.Title,
            agendaItem?.Date,
            photoDtos);
    }
}
