namespace Bluewater.Core.Dto.Gallery;

/// <summary>
/// A photo in a member's "photos of me" feed. <see cref="ThumbnailVersion"/> is the current thumbnail file id,
/// used as a cache-busting query parameter on the image URL.
/// </summary>
public record PhotoSummaryDto(
    Guid Id,
    Guid AlbumId,
    string AlbumTitle,
    Guid? ThumbnailVersion,
    string? ApprovedTitle,
    DateTime? TakenAt);
