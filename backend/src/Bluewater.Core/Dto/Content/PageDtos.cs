using System.Text.Json;
using Bluewater.Domain.Models.Content;

namespace Bluewater.Core.Dto.Content;

/// <summary>
/// Result of looking a page up by path: either the page, or (when the path matched a live opt-in
/// redirect from a moved page) only <see cref="RedirectTo"/>, the page's current href.
/// </summary>
public record PageLookupResultDto(PageViewDto? Page, string? RedirectTo);

/// <summary>
/// A page as rendered on the site (published version, a draft preview, or a revision preview).
/// </summary>
/// <param name="Content">TipTap JSON document (<c>{"type":"doc","content":[…]}</c>).</param>
/// <param name="ComponentData">
/// Server-resolved data per <c>component</c> node. Key = the node's 0-based index ("0", "1", …) among all
/// component nodes in depth-first, pre-order document order (i.e. top-to-bottom reading order).
/// </param>
/// <param name="IsPublished">False when the page has never been published (only editors get to see it then).</param>
/// <param name="HasDraft">Unpublished changes exist. Always false for callers who can't edit.</param>
public record PageViewDto(
    Guid Id,
    string Title,
    string Path,
    JsonElement Content,
    Dictionary<string, PageComponentDataDto> ComponentData,
    List<PageBreadcrumbDto> Breadcrumbs,
    List<PageChildDto> Children,
    bool IsPublished,
    bool CanEdit,
    bool HasDraft);

/// <summary>Ancestor (or the page itself, last). <see cref="Href"/> is null for group nodes.</summary>
public record PageBreadcrumbDto(string Label, string? Href);

/// <summary>A visible child of a page (sub-page or link); groups are left out.</summary>
public record PageChildDto(Guid Id, string Label, string Href, ContentNodeType Type);

/// <summary>The editor's working copy. Falls back to the published version when there are no pending changes.</summary>
public record PageDraftDto(
    Guid NodeId,
    string Title,
    JsonElement Content,
    bool HasDraft,
    bool IsPublished,
    int? PublishedRevisionNumber,
    DateTime? DraftUpdatedAt,
    string Path);

public record SavePageDraftRequest(string Title, JsonElement Content);

public record PageRevisionSummaryDto(
    Guid Id,
    int Number,
    string Title,
    DateTime PublishedAt,
    string? PublishedByName,
    bool IsCurrent);

/// <summary>A published revision, with component data resolved for previewing.</summary>
public record PageRevisionDto(
    Guid Id,
    int Number,
    string Title,
    JsonElement Content,
    Dictionary<string, PageComponentDataDto> ComponentData,
    DateTime PublishedAt,
    string? PublishedByName);

public record PageAssetDto(
    Guid Id,
    Guid NodeId,
    PageAssetKind Kind,
    string FileName,
    string ContentType,
    long Size,
    PageAssetStatus Status,
    DateTime CreatedAt);

public enum PageAssetVariant
{
    Original,
    Display,
    Thumbnail,
}
