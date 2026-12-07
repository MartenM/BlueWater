using Bluewater.Domain.Models.Content;

namespace Bluewater.Core.Dto.Content;

/// <summary>
/// A node in the admin tree view (/tools/pages), with its children nested in sort order.
/// <see cref="Path"/> is the browsable href for Page nodes ("/page/over/bestuur"), the registry path
/// for BuiltIn nodes, the URL for External nodes, and null for Group nodes.
/// </summary>
public record ContentNodeAdminDto(
    Guid Id,
    Guid? ParentId,
    ContentNodeType Type,
    string MenuLabel,
    string? Slug,
    int SortOrder,
    bool ShowInMenu,
    ContentVisibility Visibility,
    string? BuiltInRouteKey,
    string? ExternalUrl,
    string? Icon,
    List<Guid> ViewClusterIds,
    List<Guid> EditorClusterIds,
    string? Path,
    bool IsPublished,
    bool HasDraft,
    List<ContentNodeAdminDto> Children);
