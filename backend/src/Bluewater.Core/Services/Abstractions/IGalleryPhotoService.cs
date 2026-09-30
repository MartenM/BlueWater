using Bluewater.Core.Dto.Gallery;
using Bluewater.Domain.Models.Files;

namespace Bluewater.Core.Services.Abstractions;

public interface IGalleryPhotoService
{
    Task<AlbumPhotoDto> UploadAsync(Guid albumId, Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task<PhotoDetailDto> GetDetailAsync(Guid id);
    Task<(StoredFile Metadata, Stream Content)> GetImageAsync(Guid id, PhotoVariant variant, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id);
}
