using Bluewater.Core.Dto.Content;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bluewater.Api.Controllers.Api;

/// <summary>
/// Images and documents owned by a page. Upload/list need edit rights on the page; content is served to
/// anyone who may view the page (published references) or edit it, and is 404 otherwise.
/// </summary>
[ApiController]
[Route("api/pages")]
public class PageAssetsController : ControllerBase
{
    // Access can change (visibility, archive), so caches are kept private and short-lived.
    private const string CacheControl = "private, max-age=3600";

    private readonly IPageAssetService _service;

    public PageAssetsController(IPageAssetService service)
    {
        _service = service;
    }

    /// <summary>Uploads an image or document into a page.</summary>
    [Authorize]
    [HttpPost("{nodeId:guid}/assets")]
    [RequestSizeLimit(27_262_976)]
    [EndpointName("UploadPageAsset")]
    public Task<PageAssetDto> Upload(Guid nodeId, [FromForm] IFormFile file)
    {
        return _service.UploadAsync(nodeId, file.OpenReadStream(), file.FileName);
    }

    /// <summary>Lists a page's uploaded assets, newest first.</summary>
    [Authorize]
    [HttpGet("{nodeId:guid}/assets")]
    [EndpointName("ListPageAssets")]
    public Task<List<PageAssetDto>> List(Guid nodeId)
    {
        return _service.ListAsync(nodeId);
    }

    /// <summary>Streams an asset. Documents download as an attachment with their original name.</summary>
    [HttpGet("assets/{id:guid}/{variant}")]
    [Produces("application/octet-stream")]
    [EndpointName("GetPageAsset")]
    public async Task<FileResult> Get(Guid id, PageAssetVariant variant)
    {
        var (asset, metadata, content) = await _service.GetContentAsync(id, variant);
        Response.Headers.CacheControl = CacheControl;

        return asset.Kind == PageAssetKind.Document
            ? File(content, asset.ContentType, asset.FileName)
            : File(content, metadata.ContentType);
    }
}
