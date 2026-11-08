using Bluewater.Infra.Options;
using Bluewater.Infra.Services;
using Bluewater.Tests.TestSupport;
using ImageMagick;
using Microsoft.Extensions.Options;

namespace Bluewater.Tests.Services;

public class ImageProcessingServiceTests
{
    private readonly ImageProcessingService _sut = new(Options.Create(new GalleryOptions()));

    [Fact]
    public void Process_AcceptsNonSeekableStreams_AsReturnedByS3()
    {
        var original = new NonSeekableStream(TestImages.Jpeg(800, 600));
        var watermark = new NonSeekableStream(TestImages.Png(100, 50, MagickColors.Blue));

        var result = _sut.Process(original, watermark);

        using var display = new MagickImage(result.Display);
        display.Width.ShouldBe(800u);
        display.Height.ShouldBe(600u);
    }

    [Fact]
    public void Process_AutoOrients_ResizesDisplay_AndCropsSquareThumbnail()
    {
        // Orientation 6 = stored landscape, displayed rotated 90° clockwise (portrait).
        var original = TestImages.Jpeg(3000, 2000, orientation: 6);

        var result = _sut.Process(new MemoryStream(original), null);

        using var display = new MagickImage(result.Display);
        display.Width.ShouldBe(1067u);
        display.Height.ShouldBe(1600u);
        display.Format.ShouldBe(MagickFormat.Jpeg);

        using var thumbnail = new MagickImage(result.Thumbnail);
        thumbnail.Width.ShouldBe(400u);
        thumbnail.Height.ShouldBe(400u);
    }

    [Fact]
    public void Process_DoesNotUpscaleSmallImages()
    {
        var result = _sut.Process(new MemoryStream(TestImages.Jpeg(800, 600)), null);

        using var display = new MagickImage(result.Display);
        display.Width.ShouldBe(800u);
        display.Height.ShouldBe(600u);
    }

    [Fact]
    public void Process_ReadsExifDate_AndStripsAllMetadata()
    {
        var original = TestImages.Jpeg(1000, 800, orientation: 1, dateTimeOriginal: "2024:05:17 10:30:00");

        var result = _sut.Process(new MemoryStream(original), null);

        result.TakenAt.ShouldBe(new DateTime(2024, 5, 17, 10, 30, 0));
        using var display = new MagickImage(result.Display);
        display.GetExifProfile().ShouldBeNull();
        using var thumbnail = new MagickImage(result.Thumbnail);
        thumbnail.GetExifProfile().ShouldBeNull();
    }

    [Fact]
    public void Process_ReturnsNullTakenAt_WithoutExifDate()
    {
        var result = _sut.Process(new MemoryStream(TestImages.Jpeg(1000, 800)), null);

        result.TakenAt.ShouldBeNull();
    }

    [Fact]
    public void Process_AppliesWatermarkBottomRight_OnDisplayOnly()
    {
        var original = TestImages.Jpeg(2000, 1000);
        var watermark = TestImages.Png(100, 50, MagickColors.Blue);

        var result = _sut.Process(new MemoryStream(original), new MemoryStream(watermark));

        // Display is 1600x800; the watermark is scaled to 240x120 and sits 16px from the bottom-right corner.
        var watermarked = TestImages.PixelAt(result.Display, 1600 - 16 - 50, 800 - 16 - 30);
        watermarked.B.ShouldBeGreaterThan((byte)200);
        watermarked.R.ShouldBeLessThan((byte)60);

        TestImages.PixelAt(result.Display, 50, 50).R.ShouldBeGreaterThan((byte)200);
        TestImages.PixelAt(result.Thumbnail, 390, 390).R.ShouldBeGreaterThan((byte)200);
    }

    [Fact]
    public void IsSupportedImage_AcceptsJpegAndPng_AndRewindsStream()
    {
        var stream = new MemoryStream(TestImages.Jpeg(10, 10));

        _sut.IsSupportedImage(stream).ShouldBeTrue();
        stream.Position.ShouldBe(0);
        _sut.IsSupportedImage(new MemoryStream(TestImages.Png(10, 10, MagickColors.Red))).ShouldBeTrue();
    }

    [Fact]
    public void IsSupportedImage_RejectsNonImageBytes()
    {
        _sut.IsSupportedImage(new MemoryStream("this is not an image"u8.ToArray())).ShouldBeFalse();
    }
}
