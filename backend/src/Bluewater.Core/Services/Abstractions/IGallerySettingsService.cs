using Bluewater.Core.Dto.Gallery;
using Bluewater.Domain.Models.Files;

namespace Bluewater.Core.Services.Abstractions;

public interface IGallerySettingsService
{
    Task<GallerySettingsDto> GetAsync();
    Task<(StoredFile Metadata, Stream Content)> GetWatermarkAsync(CancellationToken cancellationToken = default);
    Task<GallerySettingsDto> SetWatermarkAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task ClearWatermarkAsync();
}
