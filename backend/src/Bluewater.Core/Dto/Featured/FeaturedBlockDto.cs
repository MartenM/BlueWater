namespace Bluewater.Core.Dto.Featured;

/// <summary>
/// The homepage "Uitgelicht" block as seen by the caller: the active pins when any are visible
/// (<see cref="IsPinned"/>), otherwise an automatic mix of the latest content. May be empty.
/// </summary>
public record FeaturedBlockDto(bool IsPinned, IReadOnlyList<FeaturedItemDto> Items);
