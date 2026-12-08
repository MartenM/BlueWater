using Bluewater.Api.Authorization;
using Bluewater.Core.Dto.Featured;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Groups;
using Microsoft.AspNetCore.Mvc;

namespace Bluewater.Api.Controllers.Api;

/// <summary>
/// The homepage "Uitgelicht" block. Reading the block is open to anonymous callers and filters by the caller's
/// visibility in-service (like NewsController); managing pins requires FeaturedManage.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FeaturedController : ControllerBase
{
    // Thumbnail URLs carry the file id as a cache-busting version, so the content behind a URL never changes.
    private const string ImmutableCacheControl = "private, max-age=31536000, immutable";

    private readonly IFeaturedService _service;

    public FeaturedController(IFeaturedService service)
    {
        _service = service;
    }

    /// <summary>Gets the featured block as seen by the caller: visible active pins, otherwise the latest content.</summary>
    [HttpGet]
    [EndpointName("GetFeaturedBlock")]
    public Task<FeaturedBlockDto> GetBlock()
    {
        return _service.GetBlockAsync();
    }

    /// <summary>Lists all pins, including scheduled and expired ones.</summary>
    [BlueAuthorize(BluePermission.FeaturedManage)]
    [HttpGet("pins")]
    [EndpointName("ListFeaturedPins")]
    public Task<List<FeaturedPinDto>> ListPins()
    {
        return _service.ListPinsAsync();
    }

    /// <summary>Gets a single pin.</summary>
    [BlueAuthorize(BluePermission.FeaturedManage)]
    [HttpGet("pins/{id:guid}")]
    [EndpointName("GetFeaturedPin")]
    public Task<FeaturedPinDto> GetPin(Guid id)
    {
        return _service.GetPinAsync(id);
    }

    /// <summary>Pins existing content in the featured block.</summary>
    [BlueAuthorize(BluePermission.FeaturedManage)]
    [HttpPost("pins")]
    [EndpointName("CreateFeaturedPin")]
    public Task<FeaturedPinDto> CreatePin(UpsertFeaturedPinRequest request)
    {
        return _service.CreatePinAsync(request);
    }

    /// <summary>Updates a pin.</summary>
    [BlueAuthorize(BluePermission.FeaturedManage)]
    [HttpPut("pins/{id:guid}")]
    [EndpointName("UpdateFeaturedPin")]
    public Task<FeaturedPinDto> UpdatePin(Guid id, UpsertFeaturedPinRequest request)
    {
        return _service.UpdatePinAsync(id, request);
    }

    /// <summary>Removes a pin (and its custom image).</summary>
    [BlueAuthorize(BluePermission.FeaturedManage)]
    [HttpDelete("pins/{id:guid}")]
    [EndpointName("DeleteFeaturedPin")]
    public Task DeletePin(Guid id)
    {
        return _service.DeletePinAsync(id);
    }

    /// <summary>Streams a pin's custom image, if the caller may see the pinned content.</summary>
    [HttpGet("pins/{id:guid}/thumbnail")]
    [Produces("application/octet-stream")]
    [EndpointName("GetFeaturedPinThumbnail")]
    public async Task<FileResult> GetThumbnail(Guid id)
    {
        var (metadata, content) = await _service.GetThumbnailAsync(id);
        Response.Headers.CacheControl = ImmutableCacheControl;
        return File(content, metadata.ContentType, metadata.OriginalFileName);
    }

    /// <summary>Uploads (or replaces) a pin's custom image (JPEG, PNG or WebP).</summary>
    [BlueAuthorize(BluePermission.FeaturedManage)]
    [HttpPut("pins/{id:guid}/thumbnail")]
    [RequestSizeLimit(FeaturedThumbnailRequestLimit)]
    [EndpointName("SetFeaturedPinThumbnail")]
    public Task<FeaturedPinDto> SetThumbnail(Guid id, [FromForm] IFormFile file)
    {
        return _service.SetThumbnailAsync(id, file.OpenReadStream(), file.FileName, file.ContentType);
    }

    /// <summary>Removes a pin's custom image, falling back to the content's own image.</summary>
    [BlueAuthorize(BluePermission.FeaturedManage)]
    [HttpDelete("pins/{id:guid}/thumbnail")]
    [EndpointName("ClearFeaturedPinThumbnail")]
    public Task<FeaturedPinDto> ClearThumbnail(Guid id)
    {
        return _service.ClearThumbnailAsync(id);
    }

    // A little above the service's 10 MB image limit, to leave room for the multipart envelope.
    private const long FeaturedThumbnailRequestLimit = 11L * 1024 * 1024;
}
