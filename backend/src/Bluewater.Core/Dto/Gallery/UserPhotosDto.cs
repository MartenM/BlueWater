using Bluewater.Core.Dto.Common;

namespace Bluewater.Core.Dto.Gallery;

/// <summary>
/// The photos a member is (approved-)tagged in, as visible to the caller, plus the total photo count and the
/// number of distinct other members appearing in those photos.
/// </summary>
public record UserPhotosDto(PagedResult<PhotoSummaryDto> Photos, int TotalPhotos, int CoAppearingPeopleCount);
