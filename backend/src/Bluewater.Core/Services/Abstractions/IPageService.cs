using Bluewater.Core.Dto.Content;
using Bluewater.Domain.Models.Files;

namespace Bluewater.Core.Services.Abstractions;

/// <summary>
/// CMS page content: viewing by path, draft editing, publishing and revisions.
/// Access errors: an anonymous caller who can't view a page gets <see cref="UnauthorizedAccessException"/>
/// (401 → login), a logged-in caller gets <see cref="Exceptions.BlueNotFoundException"/> (404) so restricted
/// pages aren't revealed. Edit operations throw not-found for callers without edit rights.
/// </summary>
public interface IPageService
{
    /// <summary>Looks up a published page by slug path ("over/bestuur", without "/page/"). Anonymous-capable.</summary>
    Task<PageLookupResultDto> GetByPathAsync(string path);

    Task<PageDraftDto> GetDraftAsync(Guid nodeId);
    Task<PageDraftDto> SaveDraftAsync(Guid nodeId, SavePageDraftRequest request);
    Task<PageDraftDto> DiscardDraftAsync(Guid nodeId);

    /// <summary>The working copy rendered exactly like a published page (with component data), for the editor preview.</summary>
    Task<PageViewDto> GetDraftPreviewAsync(Guid nodeId);

    Task<PageRevisionSummaryDto> PublishAsync(Guid nodeId);

    Task<List<PageRevisionSummaryDto>> ListRevisionsAsync(Guid nodeId);
    Task<PageRevisionDto> GetRevisionAsync(Guid nodeId, Guid revisionId);
    Task<PageDraftDto> RestoreRevisionToDraftAsync(Guid nodeId, Guid revisionId);

    /// <summary>
    /// Profile picture of a member shown (with photos enabled) by a memberList component on a page the caller
    /// can view — published content, or the draft for editors. Lets public pages show photos without opening
    /// up the ViewProfiles-gated profile endpoints.
    /// </summary>
    Task<(StoredFile Metadata, Stream Content)> GetMemberPictureAsync(Guid nodeId, Guid userId);
}
