using System.Globalization;
using Bluewater.Infra.Options;
using Bluewater.Infra.Services.Abstractions;
using ImageMagick;
using Microsoft.Extensions.Options;

namespace Bluewater.Infra.Services;

public class ImageProcessingService : IImageProcessingService
{
    private const int WatermarkMargin = 16;

    private static readonly HashSet<MagickFormat> SupportedFormats =
    [
        MagickFormat.Jpeg, MagickFormat.Jpg, MagickFormat.Png, MagickFormat.Heic, MagickFormat.Heif, MagickFormat.WebP
    ];

    private readonly IOptions<GalleryOptions> _options;

    public ImageProcessingService(IOptions<GalleryOptions> options)
    {
        _options = options;
    }

    public bool IsSupportedImage(Stream content)
    {
        var start = content.CanSeek ? content.Position : 0;
        try
        {
            var info = new MagickImageInfo(content);
            return SupportedFormats.Contains(info.Format);
        }
        catch (MagickException)
        {
            return false;
        }
        finally
        {
            if (content.CanSeek)
            {
                content.Position = start;
            }
        }
    }

    public ProcessedPhoto Process(Stream original, Stream? watermarkPng)
    {
        var options = _options.Value;

        using var image = new MagickImage(original);
        var takenAt = ReadTakenAt(image);

        image.AutoOrient();
        // Grayscale/CMYK sources would otherwise turn a coloured watermark gray and render poorly in browsers.
        image.ColorSpace = ColorSpace.sRGB;
        image.ColorType = ColorType.TrueColor;
        FlattenOntoWhite(image);

        using var thumbnail = image.Clone();
        thumbnail.Resize(new MagickGeometry((uint)options.ThumbnailSize, (uint)options.ThumbnailSize) { FillArea = true });
        thumbnail.Crop((uint)options.ThumbnailSize, (uint)options.ThumbnailSize, Gravity.Center);
        thumbnail.ResetPage();

        image.Resize(new MagickGeometry((uint)options.DisplayMaxSize, (uint)options.DisplayMaxSize) { Greater = true });
        if (watermarkPng is not null)
        {
            ApplyWatermark(image, watermarkPng, options.WatermarkWidthRatio);
        }

        return new ProcessedPhoto(ToJpeg(image, options.JpegQuality), ToJpeg(thumbnail, options.JpegQuality), takenAt);
    }

    private static DateTime? ReadTakenAt(IMagickImage image)
    {
        var value = image.GetExifProfile()?.GetValue(ExifTag.DateTimeOriginal)?.Value;
        return DateTime.TryParseExact(value?.Trim('\0', ' '), "yyyy:MM:dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var takenAt)
            ? takenAt
            : null;
    }

    private static void FlattenOntoWhite(IMagickImage<byte> image)
    {
        if (!image.HasAlpha)
        {
            return;
        }

        image.BackgroundColor = MagickColors.White;
        image.Alpha(AlphaOption.Remove);
    }

    private static void ApplyWatermark(IMagickImage<byte> image, Stream watermarkPng, double widthRatio)
    {
        using var watermark = new MagickImage(watermarkPng);
        var width = (uint)Math.Max(1, Math.Round(image.Width * widthRatio));
        var height = (uint)Math.Max(1, Math.Round((double)watermark.Height * width / watermark.Width));
        watermark.Resize(new MagickGeometry(width, height) { IgnoreAspectRatio = true });

        image.Composite(watermark, Gravity.Southeast, WatermarkMargin, WatermarkMargin, CompositeOperator.Over);
    }

    private static byte[] ToJpeg(IMagickImage<byte> image, int quality)
    {
        image.Strip();
        image.Quality = (uint)quality;
        return image.ToByteArray(MagickFormat.Jpeg);
    }
}
