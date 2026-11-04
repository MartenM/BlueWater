using Bluewater.Api.Authorization;
using Bluewater.Core.Dto.Content;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Groups;
using Microsoft.AspNetCore.Mvc;

namespace Bluewater.Api.Controllers.Api;

/// <summary>
/// Structural management of the content tree (/tools/pages): nodes, menu order, visibility,
/// editors, and the archive.
/// </summary>
[ApiController]
[Route("api/page-tree")]
[BlueAuthorize(BluePermission.PagesManage)]
public class PageTreeController : ControllerBase
{
    private readonly IPageTreeService _service;

    public PageTreeController(IPageTreeService service)
    {
        _service = service;
    }

    /// <summary>Gets the full live tree, with roots and children in menu order.</summary>
    [HttpGet]
    [EndpointName("GetPageTree")]
    public Task<List<ContentNodeAdminDto>> GetTree()
    {
        return _service.GetTreeAsync();
    }

    /// <summary>Creates a node as the last child of its parent (or the last root).</summary>
    [HttpPost("nodes")]
    [EndpointName("CreateContentNode")]
    public Task<ContentNodeAdminDto> Create(CreateContentNodeRequest request)
    {
        return _service.CreateAsync(request);
    }

    /// <summary>Updates a node's settings (label, slug, visibility, clusters, target, menu toggle).</summary>
    [HttpPut("nodes/{id:guid}")]
    [EndpointName("UpdateContentNode")]
    public Task<ContentNodeAdminDto> UpdateSettings(Guid id, UpdateContentNodeSettingsRequest request)
    {
        return _service.UpdateSettingsAsync(id, request);
    }

    /// <summary>Moves or reorders a node.</summary>
    [HttpPost("nodes/{id:guid}/move")]
    [EndpointName("MoveContentNode")]
    public Task Move(Guid id, MoveContentNodeRequest request)
    {
        return _service.MoveAsync(id, request);
    }

    /// <summary>Archives a node together with its whole subtree.</summary>
    [HttpPost("nodes/{id:guid}/archive")]
    [EndpointName("ArchiveContentNode")]
    public Task Archive(Guid id)
    {
        return _service.ArchiveAsync(id);
    }

    /// <summary>Lists archived subtrees, newest first.</summary>
    [HttpGet("archive")]
    [EndpointName("ListArchivedContent")]
    public Task<List<ArchivedContentBatchDto>> ListArchived()
    {
        return _service.ListArchivedAsync();
    }

    /// <summary>Restores an archived subtree.</summary>
    [HttpPost("archive/{batchId:guid}/restore")]
    [EndpointName("RestoreArchivedContent")]
    public Task Restore(Guid batchId, RestoreContentBatchRequest request)
    {
        return _service.RestoreAsync(batchId, request);
    }

    /// <summary>Lists the built-in routes that can be linked from the menu.</summary>
    [HttpGet("built-in-routes")]
    [EndpointName("ListBuiltInRoutes")]
    public List<BuiltInRouteDto> ListBuiltInRoutes()
    {
        return _service.ListBuiltInRoutes();
    }
}
