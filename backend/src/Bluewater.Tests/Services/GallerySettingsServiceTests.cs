using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Tests.TestSupport;
using ImageMagick;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class GallerySettingsServiceTests : SqliteServiceTestBase
{
    private readonly IGallerySettingsService _sut;

    public GallerySettingsServiceTests()
    {
        _sut = GetService<IGallerySettingsService>();
    }

    [Fact]
    public async Task GetAsync_ReturnsNoWatermark_ByDefault()
    {
        await CreateCurrentSeasonAsync();

        (await _sut.GetAsync()).WatermarkVersion.ShouldBeNull();
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetWatermarkAsync());
    }

    [Fact]
    public async Task SetWatermarkAsync_StoresPng_AndReferencesItFromSettings()
    {
        await CreateCurrentSeasonAsync();

        var result = await _sut.SetWatermarkAsync(new MemoryStream(TestImages.Png(100, 50, MagickColors.Blue)), "logo.png", "image/png");

        result.WatermarkVersion.ShouldNotBeNull();
        (await Db.AppSettings.AsNoTracking().SingleAsync()).GalleryWatermarkFileId.ShouldBe(result.WatermarkVersion);
        var (metadata, content) = await _sut.GetWatermarkAsync();
        await content.DisposeAsync();
        metadata.Id.ShouldBe(result.WatermarkVersion!.Value);
    }

    [Fact]
    public async Task SetWatermarkAsync_ReplacesAndDeletesPreviousFile()
    {
        await CreateCurrentSeasonAsync();
        var first = await _sut.SetWatermarkAsync(new MemoryStream(TestImages.Png(100, 50, MagickColors.Blue)), "a.png", "image/png");

        var second = await _sut.SetWatermarkAsync(new MemoryStream(TestImages.Png(100, 50, MagickColors.Red)), "b.png", "image/png");

        second.WatermarkVersion.ShouldNotBe(first.WatermarkVersion);
        (await Db.StoredFiles.AnyAsync(x => x.Id == first.WatermarkVersion)).ShouldBeFalse();
    }

    [Fact]
    public async Task SetWatermarkAsync_RejectsNonPng()
    {
        await CreateCurrentSeasonAsync();

        await Should.ThrowAsync<BlueValidationException>(() =>
            _sut.SetWatermarkAsync(new MemoryStream(TestImages.Jpeg(100, 50)), "logo.jpg", "image/jpeg"));

        (await Db.AppSettings.AsNoTracking().SingleAsync()).GalleryWatermarkFileId.ShouldBeNull();
    }

    [Fact]
    public async Task ClearWatermarkAsync_RemovesReference_AndDeletesFile()
    {
        await CreateCurrentSeasonAsync();
        var set = await _sut.SetWatermarkAsync(new MemoryStream(TestImages.Png(100, 50, MagickColors.Blue)), "logo.png", "image/png");

        await _sut.ClearWatermarkAsync();

        (await Db.AppSettings.AsNoTracking().SingleAsync()).GalleryWatermarkFileId.ShouldBeNull();
        (await Db.StoredFiles.AnyAsync(x => x.Id == set.WatermarkVersion)).ShouldBeFalse();
    }
}
