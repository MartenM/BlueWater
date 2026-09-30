namespace Bluewater.Infra.Options;

public class GalleryOptions
{
    /// <summary>Longest edge (px) of the watermarked display image; smaller originals are never upscaled.</summary>
    public int DisplayMaxSize { get; set; } = 1600;

    /// <summary>Edge (px) of the square, cover-cropped thumbnail.</summary>
    public int ThumbnailSize { get; set; } = 400;

    public int JpegQuality { get; set; } = 85;

    public long MaxUploadBytes { get; set; } = 50 * 1024 * 1024;

    /// <summary>Watermark width as a fraction of the display image width.</summary>
    public double WatermarkWidthRatio { get; set; } = 0.15;
}
