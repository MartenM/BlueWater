using Bluewater.Domain.Models.Content;

namespace Bluewater.Core.Dto.Content;

/// <summary>
/// Updates a node's live (non-versioned) settings. The node type can't change. When the slug changes
/// and <see cref="CreateRedirect"/> is set, every page in the subtree gets a 1-month redirect from its old path.
/// </summary>
public record UpdateContentNodeSettingsRequest(
    string MenuLabel,
    string? Slug,
    bool ShowInMenu,
    ContentVisibility Visibility,
    string? BuiltInRouteKey,
    string? ExternalUrl,
    List<Guid>? ViewClusterIds,
    List<Guid>? EditorClusterIds,
    bool CreateRedirect,
    string? Icon = null);
