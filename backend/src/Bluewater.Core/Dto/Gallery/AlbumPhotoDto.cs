using Bluewater.Domain.Models.Gallery;

namespace Bluewater.Core.Dto.Gallery;

/// <summary>
/// A photo in an album grid. The version fields are the current file ids, used as cache-busting query
/// parameters on the image URLs (they change whenever the photo is reprocessed). <see cref="ApprovedTitle"/> is
/// only filled for callers who may see member content (GalleryView).
/// </summary>
public record AlbumPhotoDto(
    Guid Id,
    PhotoStatus Status,
    string? FailureReason,
    DateTime? TakenAt,
    int ViewCount,
    Guid? ThumbnailVersion,
    Guid? DisplayVersion,
    string? ApprovedTitle);
