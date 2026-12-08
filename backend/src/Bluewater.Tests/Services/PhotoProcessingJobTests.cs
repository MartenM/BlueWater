using Bluewater.Domain.Models.Files;
using Bluewater.Core.Services.Gallery;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Infra.Services.Abstractions;
using Bluewater.Tests.TestSupport;
using ImageMagick;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class PhotoProcessingJobTests : SqliteServiceTestBase
{
    private readonly PhotoProcessingJob _sut;
    private readonly IFileStorageService _fileStorage;

    public PhotoProcessingJobTests()
    {
        _sut = GetService<PhotoProcessingJob>();
        _fileStorage = GetService<IFileStorageService>();
    }

    [Fact]
    public async Task ExecuteAsync_StoresDisplayAndThumbnail_AndMarksReady()
    {
        var photo = await CreatePhotoAsync(TestImages.Jpeg(2000, 1000, dateTimeOriginal: "2024:05:17 10:30:00"));

        await _sut.ExecuteAsync(photo.Id);

        var saved = await Db.Photos.AsNoTracking().SingleAsync(x => x.Id == photo.Id);
        saved.Status.ShouldBe(PhotoStatus.Ready);
        saved.FailureReason.ShouldBeNull();
        saved.TakenAt.ShouldBe(new DateTime(2024, 5, 17, 10, 30, 0, DateTimeKind.Utc));

        var (displayMetadata, display) = await _fileStorage.RetrieveAsync(saved.DisplayFileId!.Value);
        await display.DisposeAsync();
        displayMetadata.ContentType.ShouldBe("image/jpeg");

        var (_, thumbnail) = await _fileStorage.RetrieveAsync(saved.ThumbnailFileId!.Value);
        await thumbnail.DisposeAsync();
    }

    [Fact]
    public async Task ExecuteAsync_FallsBackToUploadTime_WithoutExifDate()
    {
        var photo = await CreatePhotoAsync(TestImages.Jpeg(800, 600));

        await _sut.ExecuteAsync(photo.Id);

        var saved = await Db.Photos.AsNoTracking().SingleAsync(x => x.Id == photo.Id);
        saved.TakenAt.ShouldBe(saved.CreatedAt);
    }

    [Fact]
    public async Task ExecuteAsync_MarksFailed_AndRethrows_OnUnreadableImage()
    {
        var photo = await CreatePhotoAsync("not an image"u8.ToArray());

        await Should.ThrowAsync<Exception>(() => _sut.ExecuteAsync(photo.Id));

        var saved = await Db.Photos.AsNoTracking().SingleAsync(x => x.Id == photo.Id);
        saved.Status.ShouldBe(PhotoStatus.Failed);
        saved.FailureReason.ShouldNotBeNullOrWhiteSpace();
        saved.DisplayFileId.ShouldBeNull();
    }

    [Fact]
    public async Task ExecuteAsync_Reprocess_ReplacesFiles_AndDeletesOldOnes()
    {
        var photo = await CreatePhotoAsync(TestImages.Jpeg(800, 600));
        await _sut.ExecuteAsync(photo.Id);
        var first = await Db.Photos.AsNoTracking().SingleAsync(x => x.Id == photo.Id);

        await _sut.ExecuteAsync(photo.Id);

        var second = await Db.Photos.AsNoTracking().SingleAsync(x => x.Id == photo.Id);
        second.DisplayFileId.ShouldNotBe(first.DisplayFileId);
        second.ThumbnailFileId.ShouldNotBe(first.ThumbnailFileId);
        (await Db.StoredFiles.AnyAsync(x => x.Id == first.DisplayFileId || x.Id == first.ThumbnailFileId)).ShouldBeFalse();
        (await Db.StoredFiles.AnyAsync(x => x.Id == photo.OriginalFileId)).ShouldBeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_AppliesConfiguredWatermark()
    {
        await CreateCurrentSeasonAsync();
        var watermark = await _fileStorage.StoreAsync(FileCategory.PhotosFull, new MemoryStream(TestImages.Png(100, 50, MagickColors.Blue)), "watermark.png", "image/png");
        var settings = await Db.AppSettings.SingleAsync();
        settings.GalleryWatermarkFileId = watermark.Id;
        await Db.SaveChangesAsync();
        var photo = await CreatePhotoAsync(TestImages.Jpeg(2000, 1000));

        await _sut.ExecuteAsync(photo.Id);

        var saved = await Db.Photos.AsNoTracking().SingleAsync(x => x.Id == photo.Id);
        var (_, content) = await _fileStorage.RetrieveAsync(saved.DisplayFileId!.Value);
        using var buffer = new MemoryStream();
        await using (content)
        {
            await content.CopyToAsync(buffer);
        }
        TestImages.PixelAt(buffer.ToArray(), 1600 - 16 - 50, 800 - 16 - 30).B.ShouldBeGreaterThan((byte)200);
    }

    [Fact]
    public async Task ExecuteAsync_DoesNothing_WhenAlbumWasDeleted()
    {
        var photo = await CreatePhotoAsync(TestImages.Jpeg(800, 600));
        var album = await Db.PhotoAlbums.SingleAsync(x => x.Id == photo.AlbumId);
        Db.PhotoAlbums.Remove(album);
        await Db.SaveChangesAsync();

        await _sut.ExecuteAsync(photo.Id);

        var saved = await Db.Photos.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == photo.Id);
        saved.Status.ShouldBe(PhotoStatus.Processing);
    }

    private async Task<Photo> CreatePhotoAsync(byte[] original)
    {
        var album = new PhotoAlbum { Id = Guid.NewGuid(), Title = "Album" };
        Db.PhotoAlbums.Add(album);
        await Db.SaveChangesAsync();

        var file = await _fileStorage.StoreAsync(FileCategory.PhotosFull, new MemoryStream(original), "photo.jpg", "image/jpeg");
        var photo = new Photo { Id = Guid.NewGuid(), AlbumId = album.Id, OriginalFileId = file.Id };
        Db.Photos.Add(photo);
        await Db.SaveChangesAsync();

        return photo;
    }
}
