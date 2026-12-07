using Bluewater.Domain.Models.Content;

namespace Bluewater.Core.Dto.Content;

/// <summary>Creates a node as the last child of <see cref="ParentId"/> (or as the last root when null).</summary>
public record CreateContentNodeRequest(
    Guid? ParentId,
    ContentNodeType Type,
    string MenuLabel,
    string? Slug,
    bool ShowInMenu,
    ContentVisibility Visibility,
    string? BuiltInRouteKey,
    string? ExternalUrl,
    List<Guid>? ViewClusterIds,
    List<Guid>? EditorClusterIds,
    string? Icon = null);
