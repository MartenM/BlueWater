using Bluewater.Api.Authorization;
using Bluewater.Core.Dto.Common;
using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Groups;
using Microsoft.AspNetCore.Mvc;

namespace Bluewater.Api.Controllers.Api;

/// <summary>
/// Photo gallery: albums, photo uploads and image delivery. Reading endpoints are open to anonymous
/// callers and filter by the caller's gallery permissions in-service (drafts for managers only,
/// members-only albums for GalleryView), like NewsController.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class GalleryController : ControllerBase
{
    // Image URLs carry the file id as a cache-busting version, so the content behind a URL never changes.
    private const string ImmutableCacheControl = "private, max-age=31536000, immutable";

    private readonly IGalleryAlbumService _albumService;
    private readonly IGalleryPhotoService _photoService;
    private readonly IGallerySettingsService _settingsService;

    public GalleryController(IGalleryAlbumService albumService, IGalleryPhotoService photoService, IGallerySettingsService settingsService)
    {
        _albumService = albumService;
        _photoService = photoService;
        _settingsService = settingsService;
    }

    /// <summary>Lists the albums visible to the caller, most recent first.</summary>
    [HttpGet("albums")]
    public Task<PagedResult<AlbumSummaryDto>> ListAlbums(int page = 1, int pageSize = 20)
    {
        return _albumService.ListAsync(page, pageSize);
    }

    /// <summary>Gets an album with its photos. Unprocessed photos are only included for managers.</summary>
    [HttpGet("albums/{id:guid}")]
    public Task<AlbumDto> GetAlbum(Guid id)
    {
        return _albumService.GetAsync(id);
    }

    /// <summary>Creates a new (draft) album.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpPost("albums")]
    public Task<AlbumDto> CreateAlbum(UpsertAlbumRequest request)
    {
        return _albumService.CreateAsync(request);
    }

    /// <summary>Updates an album's title, date and public flag.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpPut("albums/{id:guid}")]
    public Task<AlbumDto> UpdateAlbum(Guid id, UpsertAlbumRequest request)
    {
        return _albumService.UpdateAsync(id, request);
    }

    /// <summary>Soft-deletes an album and, with it, its photos.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpDelete("albums/{id:guid}")]
    public Task DeleteAlbum(Guid id)
    {
        return _albumService.DeleteAsync(id);
    }

    /// <summary>Publishes a draft album.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpPost("albums/{id:guid}/publish")]
    public Task PublishAlbum(Guid id)
    {
        return _albumService.PublishAsync(id);
    }

    /// <summary>Turns an album back into a draft.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpPost("albums/{id:guid}/unpublish")]
    public Task UnpublishAlbum(Guid id)
    {
        return _albumService.UnpublishAsync(id);
    }

    /// <summary>Re-runs processing (resize, thumbnail, watermark) for every photo in the album.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpPost("albums/{id:guid}/reprocess")]
    public Task ReprocessAlbum(Guid id)
    {
        return _albumService.ReprocessAsync(id);
    }

    /// <summary>Uploads one photo into an album; it is processed in the background.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpPost("albums/{id:guid}/photos")]
    [RequestSizeLimit(52_428_800)]
    public Task<AlbumPhotoDto> UploadPhoto(Guid id, [FromForm] IFormFile file)
    {
        return _photoService.UploadAsync(id, file.OpenReadStream(), file.FileName, file.ContentType);
    }

    /// <summary>Gets a photo with its previous/next neighbours in the album, and counts the view.</summary>
    [HttpGet("photos/{id:guid}")]
    public Task<PhotoDetailDto> GetPhoto(Guid id)
    {
        return _photoService.GetDetailAsync(id);
    }

    /// <summary>Soft-deletes a photo.</summary>
    [BlueAuthorize(BluePermission.GalleryModerate)]
    [HttpDelete("photos/{id:guid}")]
    public Task DeletePhoto(Guid id)
    {
        return _photoService.DeleteAsync(id);
    }

    /// <summary>Streams a photo's square thumbnail, e.g. for use as an &lt;img src&gt;.</summary>
    [HttpGet("photos/{id:guid}/thumbnail")]
    [Produces("application/octet-stream")]
    public Task<FileResult> GetThumbnail(Guid id)
    {
        return GetImage(id, PhotoVariant.Thumbnail);
    }

    /// <summary>Streams a photo's watermarked display image.</summary>
    [HttpGet("photos/{id:guid}/display")]
    [Produces("application/octet-stream")]
    public Task<FileResult> GetDisplay(Guid id)
    {
        return GetImage(id, PhotoVariant.Display);
    }

    /// <summary>Downloads the original upload (managers only).</summary>
    [HttpGet("photos/{id:guid}/original")]
    [Produces("application/octet-stream")]
    public Task<FileResult> GetOriginal(Guid id)
    {
        return GetImage(id, PhotoVariant.Original);
    }

    /// <summary>Gets the gallery settings (whether a watermark is set).</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpGet("settings")]
    public Task<GallerySettingsDto> GetSettings()
    {
        return _settingsService.GetAsync();
    }

    /// <summary>Streams the current watermark PNG.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpGet("settings/watermark")]
    [Produces("application/octet-stream")]
    public async Task<FileResult> GetWatermark()
    {
        var (metadata, content) = await _settingsService.GetWatermarkAsync();
        return File(content, metadata.ContentType, metadata.OriginalFileName);
    }

    /// <summary>Uploads (or replaces) the PNG watermark applied to newly processed photos.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpPut("settings/watermark")]
    public Task<GallerySettingsDto> SetWatermark([FromForm] IFormFile file)
    {
        return _settingsService.SetWatermarkAsync(file.OpenReadStream(), file.FileName, file.ContentType);
    }

    /// <summary>Removes the watermark.</summary>
    [BlueAuthorize(BluePermission.GalleryManage)]
    [HttpDelete("settings/watermark")]
    public Task ClearWatermark()
    {
        return _settingsService.ClearWatermarkAsync();
    }

    private async Task<FileResult> GetImage(Guid id, PhotoVariant variant)
    {
        var (metadata, content) = await _photoService.GetImageAsync(id, variant);
        Response.Headers.CacheControl = ImmutableCacheControl;
        return File(content, metadata.ContentType, metadata.OriginalFileName);
    }
}
