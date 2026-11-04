using Bluewater.Core.Dto.Content;

namespace Bluewater.Core.Services.Abstractions;

/// <summary>Structural management of the content tree (PagesManage only; enforced at the controller).</summary>
public interface IPageTreeService
{
    Task<List<ContentNodeAdminDto>> GetTreeAsync();
    Task<ContentNodeAdminDto> CreateAsync(CreateContentNodeRequest request);
    Task<ContentNodeAdminDto> UpdateSettingsAsync(Guid id, UpdateContentNodeSettingsRequest request);
    Task MoveAsync(Guid id, MoveContentNodeRequest request);

    /// <summary>Archives (soft-deletes) the node and its whole subtree as one restorable batch.</summary>
    Task ArchiveAsync(Guid id);

    Task<List<ArchivedContentBatchDto>> ListArchivedAsync();
    Task RestoreAsync(Guid batchId, RestoreContentBatchRequest request);
    List<BuiltInRouteDto> ListBuiltInRoutes();
}
