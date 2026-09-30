namespace Bluewater.Core.Dto.Gallery;

/// <summary>
/// Wraps the profile teaser photo so "no photo" is a regular 200 response with a null <see cref="Photo"/>,
/// rather than a 204 the generated client doesn't expect.
/// </summary>
public record RandomUserPhotoDto(PhotoSummaryDto? Photo);
