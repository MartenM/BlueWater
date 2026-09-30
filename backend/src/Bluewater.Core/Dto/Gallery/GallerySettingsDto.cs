namespace Bluewater.Core.Dto.Gallery;

/// <summary><see cref="WatermarkVersion"/> is the watermark's file id (null when none is set).</summary>
public record GallerySettingsDto(Guid? WatermarkVersion);
