using Bluewater.Domain.Models.Files;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Infra.Context;
using Bluewater.Infra.Services.Abstractions;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bluewater.Core.Services.Gallery;

/// <summary>
/// Turns an uploaded original into the watermarked display image and the thumbnail. Also used to
/// reprocess (e.g. after a watermark change): new files are stored first, then the old ones deleted,
/// so file ids — and therefore cache-busted image URLs — always change.
/// </summary>
public class PhotoProcessingJob
{
    private readonly BluewaterContext _db;
    private readonly IFileStorageService _fileStorageService;
    private readonly IImageProcessingService _imageProcessingService;
    private readonly ILogger<PhotoProcessingJob> _logger;

    public PhotoProcessingJob(BluewaterContext db, IFileStorageService fileStorageService, IImageProcessingService imageProcessingService, ILogger<PhotoProcessingJob> logger)
    {
        _db = db;
        _fileStorageService = fileStorageService;
        _imageProcessingService = imageProcessingService;
        _logger = logger;
    }

    // Retries are globally disabled; processing failures (e.g. a locked file share) are often transient.
    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(Guid photoId)
    {
        var photo = await _db.Photos.FirstOrDefaultAsync(x => x.Id == photoId);
        if (photo is null)
        {
            // Deleted (or its album deleted) before the job ran.
            return;
        }

        try
        {
            var processed = await ProcessAsync(photo);

            var display = await _fileStorageService.StoreAsync(FileCategory.PhotosDisplay, new MemoryStream(processed.Display), $"{photo.Id}-display.jpg", "image/jpeg");
            var thumbnail = await _fileStorageService.StoreAsync(FileCategory.PhotosThumbnails, new MemoryStream(processed.Thumbnail), $"{photo.Id}-thumb.jpg", "image/jpeg");

            var oldFileIds = new[] { photo.DisplayFileId, photo.ThumbnailFileId };

            photo.DisplayFileId = display.Id;
            photo.ThumbnailFileId = thumbnail.Id;
            photo.TakenAt = processed.TakenAt ?? photo.TakenAt ?? photo.CreatedAt;
            photo.Status = PhotoStatus.Ready;
            photo.FailureReason = null;
            await _db.SaveChangesAsync();

            foreach (var oldFileId in oldFileIds.OfType<Guid>())
            {
                await _fileStorageService.DeleteAsync(oldFileId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process photo {PhotoId}", photoId);

            photo.Status = PhotoStatus.Failed;
            photo.FailureReason = ex.Message;
            await _db.SaveChangesAsync();
            throw;
        }
    }

    private async Task<ProcessedPhoto> ProcessAsync(Photo photo)
    {
        var (_, original) = await _fileStorageService.RetrieveAsync(photo.OriginalFileId);
        await using var originalStream = original;

        var watermarkFileId = await _db.AppSettings.Select(x => x.GalleryWatermarkFileId).FirstOrDefaultAsync();
        if (watermarkFileId is null)
        {
            return _imageProcessingService.Process(originalStream, null);
        }

        var (_, watermark) = await _fileStorageService.RetrieveAsync(watermarkFileId.Value);
        await using var watermarkStream = watermark;
        return _imageProcessingService.Process(originalStream, watermarkStream);
    }
}
