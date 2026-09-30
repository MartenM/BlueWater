using Bluewater.Core.Dto.Gallery;

namespace Bluewater.Core.Services.Abstractions;

public interface IUserPhotoFeedService
{
    Task<UserPhotosDto> GetAsync(Guid userId, int page, int pageSize);
    Task<RandomUserPhotoDto> GetRandomAsync(Guid userId);
}
