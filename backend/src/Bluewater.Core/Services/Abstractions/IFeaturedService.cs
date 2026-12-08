using Bluewater.Core.Dto.Featured;
using Bluewater.Domain.Models.Files;

namespace Bluewater.Core.Services.Abstractions;

/// <summary>The homepage "Uitgelicht" block and the pins editors manage for it.</summary>
public interface IFeaturedService
{
    /// <summary>The block as seen by the caller: visible active pins, otherwise the automatic carousel.</summary>
    Task<FeaturedBlockDto> GetBlockAsync();

    Task<List<FeaturedPinDto>> ListPinsAsync();
    Task<FeaturedPinDto> GetPinAsync(Guid id);
    Task<FeaturedPinDto> CreatePinAsync(UpsertFeaturedPinRequest request);
    Task<FeaturedPinDto> UpdatePinAsync(Guid id, UpsertFeaturedPinRequest request);
    Task DeletePinAsync(Guid id);

    Task<FeaturedPinDto> SetThumbnailAsync(Guid id, Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task<FeaturedPinDto> ClearThumbnailAsync(Guid id);

    /// <summary>A pin's custom image; not found unless the caller may see the pinned content (or manages pins).</summary>
    Task<(StoredFile Metadata, Stream Content)> GetThumbnailAsync(Guid id, CancellationToken cancellationToken = default);
}
