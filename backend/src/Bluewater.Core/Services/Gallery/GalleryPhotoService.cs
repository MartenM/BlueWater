using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Files;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Context;
using Bluewater.Infra.Options;
using Bluewater.Infra.Services.Abstractions;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bluewater.Core.Services.Gallery;

public class GalleryPhotoService : IGalleryPhotoService
{
    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _fileStorageService;
    private readonly IImageProcessingService _imageProcessingService;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly GalleryOptions _options;

    public GalleryPhotoService(
        BluewaterContext db,
        ICurrentUserService currentUser,
        IFileStorageService fileStorageService,
        IImageProcessingService imageProcessingService,
        IBackgroundJobClient backgroundJobClient,
        IOptions<GalleryOptions> options)
    {
        _db = db;
        _currentUser = currentUser;
        _fileStorageService = fileStorageService;
        _imageProcessingService = imageProcessingService;
        _backgroundJobClient = backgroundJobClient;
        _options = options.Value;
    }

    public async Task<AlbumPhotoDto> UploadAsync(Guid albumId, Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        if (!await _db.PhotoAlbums.AnyAsync(x => x.Id == albumId, cancellationToken))
        {
            throw new BlueNotFoundException($"PhotoAlbum '{albumId}' was not found.");
        }

        var buffered = new MemoryStream();
        await content.CopyToAsync(buffered, cancellationToken);

        if (buffered.Length > _options.MaxUploadBytes)
        {
            throw new BlueValidationException($"Foto is te groot (maximaal {_options.MaxUploadBytes / (1024 * 1024)} MB).");
        }

        buffered.Position = 0;
        if (!_imageProcessingService.IsSupportedImage(buffered))
        {
            throw new BlueValidationException("Alleen foto's (JPEG, PNG, HEIC of WebP) zijn toegestaan.");
        }

        buffered.Position = 0;
        var original = await _fileStorageService.StoreAsync(FileCategory.PhotosFull, buffered, fileName, contentType, cancellationToken);

        var photo = new Photo
        {
            Id = Guid.NewGuid(),
            AlbumId = albumId,
            OriginalFileId = original.Id,
            Status = PhotoStatus.Processing
        };

        _db.Photos.Add(photo);
        await _db.SaveChangesAsync(cancellationToken);

        _backgroundJobClient.Enqueue<PhotoProcessingJob>(job => job.ExecuteAsync(photo.Id));

        return new AlbumPhotoDto(photo.Id, photo.Status, null, null, 0, null, null, null);
    }

    public async Task<PhotoDetailDto> GetDetailAsync(Guid id)
    {
        var photo = await _db.Photos.VisiblePhotos(_currentUser)
            .Where(x => x.Id == id && x.Status == PhotoStatus.Ready)
            .Select(x => new { x.Id, x.AlbumId, AlbumTitle = x.Album.Title, x.TakenAt, x.ViewCount, x.DisplayFileId })
            .FirstOrDefaultAsync()
            ?? throw new BlueNotFoundException($"Photo '{id}' was not found.");

        // Albums hold at most a few hundred photos, so neighbours are resolved from the ordered id list
        // (same order as the album grid) rather than with a (TakenAt, Id) keyset comparison.
        var orderedIds = await _db.Photos
            .Where(x => x.AlbumId == photo.AlbumId && x.Status == PhotoStatus.Ready)
            .OrderBy(x => x.TakenAt)
            .ThenBy(x => x.Id)
            .Select(x => x.Id)
            .ToListAsync();
        var index = orderedIds.IndexOf(photo.Id);

        // Visibility was checked above; a direct update skips audit stamping, which views shouldn't trigger.
        await _db.Photos
            .IgnoreQueryFilters()
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ViewCount, x => x.ViewCount + 1));

        string? approvedTitle = null;
        List<TaggedMemberDto> tags = [];
        ModerationStatus? myTagStatus = null;
        if (GalleryVisibility.CanSeeMemberContent(_currentUser))
        {
            approvedTitle = await _db.PhotoTitles
                .Where(x => x.PhotoId == id && x.Status == ModerationStatus.Approved)
                .Select(x => x.Text)
                .FirstOrDefaultAsync();

            var taggedUsers = await _db.PhotoTags
                .Where(x => x.PhotoId == id && x.Status == ModerationStatus.Approved)
                .Select(x => x.User)
                .OrderBy(x => x.Firstname).ThenBy(x => x.Surname)
                .ToListAsync();
            tags = taggedUsers.Select(x => new TaggedMemberDto(x.Id, x.Fullname)).ToList();

            myTagStatus = await _db.PhotoTags
                .Where(x => x.PhotoId == id && x.UserId == _currentUser.Id && x.Status != ModerationStatus.Rejected)
                .Select(x => (ModerationStatus?)x.Status)
                .FirstOrDefaultAsync();
        }

        return new PhotoDetailDto(
            photo.Id,
            photo.AlbumId,
            photo.AlbumTitle,
            index > 0 ? orderedIds[index - 1] : null,
            index >= 0 && index < orderedIds.Count - 1 ? orderedIds[index + 1] : null,
            photo.TakenAt,
            photo.ViewCount + 1,
            photo.DisplayFileId,
            approvedTitle,
            tags,
            myTagStatus);
    }

    public async Task<(StoredFile Metadata, Stream Content)> GetImageAsync(Guid id, PhotoVariant variant, CancellationToken cancellationToken = default)
    {
        if (variant == PhotoVariant.Original && !_currentUser.HasPermission(BluePermission.GalleryManage))
        {
            throw new BlueNotFoundException($"Photo '{id}' was not found.");
        }

        var photo = await _db.Photos.VisiblePhotos(_currentUser)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new BlueNotFoundException($"Photo '{id}' was not found.");

        var fileId = variant switch
        {
            PhotoVariant.Thumbnail => photo.ThumbnailFileId,
            PhotoVariant.Display => photo.DisplayFileId,
            _ => photo.OriginalFileId
        } ?? throw new BlueNotFoundException($"Photo '{id}' has not been processed yet.");

        return await _fileStorageService.RetrieveAsync(fileId, cancellationToken);
    }

    public async Task DeleteAsync(Guid id)
    {
        var photo = await _db.Photos.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new BlueNotFoundException($"Photo '{id}' was not found.");

        // Soft delete only - files are kept so the photo can be restored.
        _db.Photos.Remove(photo);
        await _db.SaveChangesAsync();
    }
}
