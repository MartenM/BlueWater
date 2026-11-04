using Bluewater.Core.Dto.Content;
using Bluewater.Core.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bluewater.Api.Controllers.Api;

/// <summary>
/// CMS page content. Viewing is anonymous-capable with access checked in-service (401 for anonymous
/// callers who must log in, 404 for logged-in callers without access). Editing requires edit rights on
/// the page (PagesManage or an editor cluster on the page or an ancestor); others get 404.
/// </summary>
[ApiController]
[Route("api/pages")]
public class PagesController : ControllerBase
{
    private readonly IPageService _service;

    public PagesController(IPageService service)
    {
        _service = service;
    }

    /// <summary>Gets a published page by its slug path (e.g. "over/bestuur"), or where it moved to.</summary>
    [HttpGet("by-path")]
    [EndpointName("GetPageByPath")]
    public Task<PageLookupResultDto> GetByPath([FromQuery] string path)
    {
        return _service.GetByPathAsync(path);
    }

    /// <summary>Gets the editor's working copy (pending draft, or the published version).</summary>
    [Authorize]
    [HttpGet("{id:guid}/draft")]
    [EndpointName("GetPageDraft")]
    public Task<PageDraftDto> GetDraft(Guid id)
    {
        return _service.GetDraftAsync(id);
    }

    /// <summary>Saves the draft title and content (validated and normalized).</summary>
    [Authorize]
    [HttpPut("{id:guid}/draft")]
    [EndpointName("SavePageDraft")]
    public Task<PageDraftDto> SaveDraft(Guid id, SavePageDraftRequest request)
    {
        return _service.SaveDraftAsync(id, request);
    }

    /// <summary>Discards pending changes, returning to the published version.</summary>
    [Authorize]
    [HttpDelete("{id:guid}/draft")]
    [EndpointName("DiscardPageDraft")]
    public Task<PageDraftDto> DiscardDraft(Guid id)
    {
        return _service.DiscardDraftAsync(id);
    }

    /// <summary>Renders the working copy like a published page, for previewing.</summary>
    [Authorize]
    [HttpGet("{id:guid}/draft/preview")]
    [EndpointName("PreviewPageDraft")]
    public Task<PageViewDto> PreviewDraft(Guid id)
    {
        return _service.GetDraftPreviewAsync(id);
    }

    /// <summary>Publishes the draft as a new revision.</summary>
    [Authorize]
    [HttpPost("{id:guid}/publish")]
    [EndpointName("PublishPage")]
    public Task<PageRevisionSummaryDto> Publish(Guid id)
    {
        return _service.PublishAsync(id);
    }

    /// <summary>Lists published revisions, newest first.</summary>
    [Authorize]
    [HttpGet("{id:guid}/revisions")]
    [EndpointName("ListPageRevisions")]
    public Task<List<PageRevisionSummaryDto>> ListRevisions(Guid id)
    {
        return _service.ListRevisionsAsync(id);
    }

    /// <summary>Gets one revision with its component data, for previewing.</summary>
    [Authorize]
    [HttpGet("{id:guid}/revisions/{revisionId:guid}")]
    [EndpointName("GetPageRevision")]
    public Task<PageRevisionDto> GetRevision(Guid id, Guid revisionId)
    {
        return _service.GetRevisionAsync(id, revisionId);
    }

    /// <summary>Copies a revision into the draft (publish to make it live again).</summary>
    [Authorize]
    [HttpPost("{id:guid}/revisions/{revisionId:guid}/restore")]
    [EndpointName("RestorePageRevision")]
    public Task<PageDraftDto> RestoreRevision(Guid id, Guid revisionId)
    {
        return _service.RestoreRevisionToDraftAsync(id, revisionId);
    }

    /// <summary>Streams the profile picture of a member shown by a member list on this page.</summary>
    [HttpGet("{id:guid}/members/{userId:guid}/picture")]
    [Produces("application/octet-stream")]
    [EndpointName("GetPageMemberPicture")]
    public async Task<FileResult> GetMemberPicture(Guid id, Guid userId)
    {
        var (metadata, content) = await _service.GetMemberPictureAsync(id, userId);
        Response.Headers.CacheControl = "private, max-age=3600";
        return File(content, metadata.ContentType);
    }
}
