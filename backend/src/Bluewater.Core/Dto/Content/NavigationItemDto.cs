namespace Bluewater.Core.Dto.Content;

/// <summary>
/// One navbar entry, already filtered for the caller. <see cref="Href"/> is null for group nodes
/// (they only open a dropdown). <see cref="External"/> marks links leaving the site. <see cref="Icon"/> is an
/// optional Lucide icon name (kebab-case, as on lucide.dev/icons).
/// </summary>
public record NavigationItemDto(
    Guid Id,
    string Label,
    string? Icon,
    string? Href,
    bool External,
    List<NavigationItemDto> Children);
