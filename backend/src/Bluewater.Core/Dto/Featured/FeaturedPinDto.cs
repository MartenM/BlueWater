using Bluewater.Domain.Models.Featured;

namespace Bluewater.Core.Dto.Featured;

public enum FeaturedPinStatus
{
    Scheduled,
    Active,
    Expired,
}

/// <summary>
/// A pin as managed in /tools/featured. <see cref="ContentTitle"/> is null when the pinned content has since
/// been deleted. <see cref="ThumbnailUrl"/> is relative to the API base URL, null without a custom image.
/// </summary>
public record FeaturedPinDto(
    Guid Id,
    FeaturedContentType ContentType,
    Guid ContentId,
    string? ContentTitle,
    string? ThumbnailUrl,
    DateTime? StartsAt,
    DateTime? ExpiresAt,
    int SortOrder,
    FeaturedPinStatus Status);
