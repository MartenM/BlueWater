using Bluewater.Domain.Models.Files;
using Bluewater.Domain.Models.Content;
using Bluewater.Infra.Context;
using Bluewater.Infra.Services.Abstractions;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bluewater.Core.Services.Content;

/// <summary>Creates the display image and thumbnail for an uploaded page image. Unlike gallery photos: no watermark.</summary>
public class PageAssetProcessingJob
{
    private readonly BluewaterContext _db;
    private readonly IFileStorageService _fileStorage;
    private readonly IImageProcessingService _imageProcessing;
    private readonly ILogger<PageAssetProcessingJob> _logger;

    public PageAssetProcessingJob(BluewaterContext db, IFileStorageService fileStorage, IImageProcessingService imageProcessing, ILogger<PageAssetProcessingJob> logger)
    {
        _db = db;
        _fileStorage = fileStorage;
        _imageProcessing = imageProcessing;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(Guid assetId)
    {
        var asset = await _db.PageAssets.FirstOrDefaultAsync(a => a.Id == assetId);
        if (asset is null) return; // Page archived (or asset removed) before the job ran.

        try
        {
            var (_, original) = await _fileStorage.RetrieveAsync(asset.OriginalFileId);
            ProcessedPhoto processed;
            await using (original)
            {
                processed = _imageProcessing.Process(original, watermarkPng: null);
            }

            var display = await _fileStorage.StoreAsync(FileCategory.PhotosDisplay, new MemoryStream(processed.Display), $"{asset.Id}-display.jpg", "image/jpeg");
            var thumbnail = await _fileStorage.StoreAsync(FileCategory.PhotosThumbnails, new MemoryStream(processed.Thumbnail), $"{asset.Id}-thumb.jpg", "image/jpeg");

            asset.DisplayFileId = display.Id;
            asset.ThumbnailFileId = thumbnail.Id;
            asset.Status = PageAssetStatus.Ready;
            asset.FailureReason = null;
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process page asset {AssetId}", assetId);
            asset.Status = PageAssetStatus.Failed;
            asset.FailureReason = ex.Message;
            await _db.SaveChangesAsync();
            throw;
        }
    }
}
