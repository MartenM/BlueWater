namespace Bluewater.Core.Dto.Content;

/// <summary>
/// One navbar entry, already filtered for the caller. <see cref="Href"/> is null for group nodes
/// (they only open a dropdown). <see cref="External"/> marks links leaving the site.
/// </summary>
public record NavigationItemDto(
    Guid Id,
    string Label,
    string? Href,
    bool External,
    List<NavigationItemDto> Children);
