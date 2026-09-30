using Bluewater.Core.Dto.Common;
using Bluewater.Core.Dto.Gallery;

namespace Bluewater.Core.Services.Abstractions;

public interface IGalleryAlbumService
{
    Task<PagedResult<AlbumSummaryDto>> ListAsync(int page, int pageSize, Guid? agendaItemId = null);
    Task<AlbumDto> GetAsync(Guid id);
    Task<AlbumDto> CreateAsync(UpsertAlbumRequest request);
    Task<AlbumDto> UpdateAsync(Guid id, UpsertAlbumRequest request);
    Task PublishAsync(Guid id);
    Task UnpublishAsync(Guid id);
    Task DeleteAsync(Guid id);
    Task ReprocessAsync(Guid id);
}
