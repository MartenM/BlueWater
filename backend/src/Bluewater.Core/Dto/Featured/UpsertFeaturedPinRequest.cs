using Bluewater.Domain.Models.Featured;

namespace Bluewater.Core.Dto.Featured;

/// <summary>Creates or updates a pin. Dates are UTC; null means open-ended.</summary>
public record UpsertFeaturedPinRequest(
    FeaturedContentType ContentType,
    Guid ContentId,
    DateTime? StartsAt,
    DateTime? ExpiresAt,
    int SortOrder);
