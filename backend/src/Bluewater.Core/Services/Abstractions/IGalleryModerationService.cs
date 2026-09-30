using Bluewater.Core.Dto.Gallery;

namespace Bluewater.Core.Services.Abstractions;

public interface IGalleryModerationService
{
    Task<ModerationQueueDto> GetQueueAsync();
    Task ReviewTagsAsync(ReviewRequest request);
    Task ReviewTitlesAsync(ReviewRequest request);
}
