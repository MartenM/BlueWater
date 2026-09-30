using ImageMagick;

namespace Bluewater.Tests.TestSupport;

/// <summary>Builds in-memory test images with Magick.NET (shared by the gallery processing tests).</summary>
public static class TestImages
{
    public static byte[] Jpeg(uint width, uint height, ushort? orientation = null, string? dateTimeOriginal = null)
    {
        using var image = new MagickImage(MagickColors.White, width, height);

        if (orientation is not null || dateTimeOriginal is not null)
        {
            var exif = new ExifProfile();
            if (orientation is not null)
            {
                exif.SetValue(ExifTag.Orientation, orientation.Value);
                // The JPEG encoder writes the Orientation property over the profile's tag.
                image.Orientation = (OrientationType)orientation.Value;
            }
            if (dateTimeOriginal is not null)
            {
                exif.SetValue(ExifTag.DateTimeOriginal, dateTimeOriginal);
            }
            image.SetProfile(exif);
        }

        return image.ToByteArray(MagickFormat.Jpeg);
    }

    public static byte[] Png(uint width, uint height, MagickColor color)
    {
        using var image = new MagickImage(color, width, height);
        return image.ToByteArray(MagickFormat.Png);
    }

    public static IMagickColor<byte> PixelAt(byte[] image, int x, int y)
    {
        using var magickImage = new MagickImage(image);
        return magickImage.GetPixels().GetPixel(x, y).ToColor()!;
    }
}
