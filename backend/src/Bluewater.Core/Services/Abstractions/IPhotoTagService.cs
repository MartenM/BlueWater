using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Dto.Profile;

namespace Bluewater.Core.Services.Abstractions;

public interface IPhotoTagService
{
    Task TagAsync(Guid photoId, TagPhotoRequest request);
    Task RemoveOwnTagAsync(Guid photoId);
    Task RemoveTagAsync(Guid photoId, Guid userId);
    Task<List<ActiveMemberDto>> SearchMembersAsync(string? search, CancellationToken ct = default);
}
