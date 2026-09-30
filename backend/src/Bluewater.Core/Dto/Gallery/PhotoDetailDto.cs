namespace Bluewater.Core.Dto.Gallery;

public record PhotoDetailDto(
    Guid Id,
    Guid AlbumId,
    string AlbumTitle,
    Guid? PrevId,
    Guid? NextId,
    DateTime? TakenAt,
    int ViewCount,
    Guid? DisplayVersion);
