using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Services.Imaging;
using Bluewater.Domain.Models.Files;
using Bluewater.Infra.Context;
using Bluewater.Infra.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Gallery;

/// <summary>
/// The gallery watermark: a PNG overlay stored as a StoredFile and referenced from the app settings row.
/// Changing it only affects photos processed afterwards - existing albums need a reprocess.
/// </summary>
public class GallerySettingsService : IGallerySettingsService
{
    private readonly BluewaterContext _db;
    private readonly IFileStorageService _fileStorageService;

    public GallerySettingsService(BluewaterContext db, IFileStorageService fileStorageService)
    {
        _db = db;
        _fileStorageService = fileStorageService;
    }

    public async Task<GallerySettingsDto> GetAsync()
    {
        var watermarkFileId = await _db.AppSettings.Select(x => x.GalleryWatermarkFileId).FirstOrDefaultAsync();
        return new GallerySettingsDto(watermarkFileId);
    }

    public async Task<(StoredFile Metadata, Stream Content)> GetWatermarkAsync(CancellationToken cancellationToken = default)
    {
        var watermarkFileId = await _db.AppSettings.Select(x => x.GalleryWatermarkFileId).FirstOrDefaultAsync(cancellationToken)
            ?? throw new BlueNotFoundException("No gallery watermark has been set.");

        return await _fileStorageService.RetrieveAsync(watermarkFileId, cancellationToken);
    }

    public async Task<GallerySettingsDto> SetWatermarkAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        var buffered = new MemoryStream();
        await content.CopyToAsync(buffered, cancellationToken);

        if (!PngDimensionReader.TryReadDimensions(buffered.ToArray(), out _))
        {
            throw new BlueValidationException("Het watermerk moet een PNG-afbeelding zijn.");
        }

        var settings = await _db.AppSettings.FirstAsync(cancellationToken);
        var oldFileId = settings.GalleryWatermarkFileId;

        buffered.Position = 0;
        var storedFile = await _fileStorageService.StoreAsync(FileCategory.Branding, buffered, fileName, contentType, cancellationToken);

        settings.GalleryWatermarkFileId = storedFile.Id;
        await _db.SaveChangesAsync(cancellationToken);

        if (oldFileId is not null)
        {
            await _fileStorageService.DeleteAsync(oldFileId.Value, cancellationToken);
        }

        return new GallerySettingsDto(storedFile.Id);
    }

    public async Task ClearWatermarkAsync()
    {
        var settings = await _db.AppSettings.FirstAsync();
        var oldFileId = settings.GalleryWatermarkFileId;
        if (oldFileId is null)
        {
            return;
        }

        settings.GalleryWatermarkFileId = null;
        await _db.SaveChangesAsync();
        await _fileStorageService.DeleteAsync(oldFileId.Value);
    }
}
