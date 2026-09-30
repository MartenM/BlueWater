using Bluewater.Core.Dto.Gallery;

namespace Bluewater.Core.Services.Abstractions;

public interface IPhotoTitleService
{
    Task ProposeAsync(Guid photoId, ProposePhotoTitleRequest request);
}
