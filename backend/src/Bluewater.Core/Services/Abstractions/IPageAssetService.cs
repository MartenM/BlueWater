using Bluewater.Core.Dto.Content;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Files;

namespace Bluewater.Core.Services.Abstractions;

/// <summary>Images and documents owned by a single page; access follows that page.</summary>
public interface IPageAssetService
{
    /// <summary>Uploads a file into a page (editors only). Images are resized in the background.</summary>
    Task<PageAssetDto> UploadAsync(Guid nodeId, Stream content, string fileName, CancellationToken cancellationToken = default);

    Task<List<PageAssetDto>> ListAsync(Guid nodeId);

    /// <summary>
    /// Streams an asset. Allowed for editors of the owning page, or for viewers when the asset is
    /// referenced by the published version. Anything else (incl. archived pages) is not found.
    /// </summary>
    Task<(PageAsset Asset, StoredFile Metadata, Stream Content)> GetContentAsync(Guid assetId, PageAssetVariant variant, CancellationToken cancellationToken = default);
}
