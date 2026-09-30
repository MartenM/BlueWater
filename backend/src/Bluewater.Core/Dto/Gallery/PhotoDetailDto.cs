using Bluewater.Domain.Models.Gallery;

namespace Bluewater.Core.Dto.Gallery;

/// <summary>
/// A single photo. <see cref="ApprovedTitle"/>, <see cref="Tags"/> and <see cref="MyTagStatus"/> are only
/// filled for callers who may see member names (GalleryView); anonymous visitors get the image only.
/// </summary>

public record PhotoDetailDto(
    Guid Id,
    Guid AlbumId,
    string AlbumTitle,
    Guid? PrevId,
    Guid? NextId,
    DateTime? TakenAt,
    int ViewCount,
    Guid? DisplayVersion,
    string? ApprovedTitle,
    IReadOnlyList<TaggedMemberDto> Tags,
    ModerationStatus? MyTagStatus);
