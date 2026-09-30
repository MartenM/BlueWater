using Bluewater.Api.Authorization;
using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Groups;
using Microsoft.AspNetCore.Mvc;

namespace Bluewater.Api.Controllers.Api;

/// <summary>Moderation queue for pending photo tags and titles.</summary>
[ApiController]
[Route("api/gallery/moderation")]
[BlueAuthorize(BluePermission.GalleryModerate)]
public class GalleryModerationController : ControllerBase
{
    private readonly IGalleryModerationService _moderationService;

    public GalleryModerationController(IGalleryModerationService moderationService)
    {
        _moderationService = moderationService;
    }

    /// <summary>Gets all pending tags and titles, grouped by submitter.</summary>
    [HttpGet]
    [EndpointName("GetGalleryModerationQueue")]
    public Task<ModerationQueueDto> GetQueue()
    {
        return _moderationService.GetQueueAsync();
    }

    /// <summary>Approves or rejects a batch of pending tags.</summary>
    [HttpPost("tags/review")]
    [EndpointName("ReviewPhotoTags")]
    public Task ReviewTags(ReviewRequest request)
    {
        return _moderationService.ReviewTagsAsync(request);
    }

    /// <summary>Approves or rejects a batch of pending titles. Approving a title supersedes the photo's current one.</summary>
    [HttpPost("titles/review")]
    [EndpointName("ReviewPhotoTitles")]
    public Task ReviewTitles(ReviewRequest request)
    {
        return _moderationService.ReviewTitlesAsync(request);
    }
}
