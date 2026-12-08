using Bluewater.Domain.Models.Files;
using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Services.Gallery;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Services.Abstractions;
using Bluewater.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class GalleryPhotoServiceTests : SqliteServiceTestBase
{
    private readonly IGalleryPhotoService _sut;
    private readonly IFileStorageService _fileStorage;

    public GalleryPhotoServiceTests()
    {
        _sut = GetService<IGalleryPhotoService>();
        _fileStorage = GetService<IFileStorageService>();
    }

    [Fact]
    public async Task UploadAsync_StoresOriginal_CreatesProcessingPhoto_AndEnqueuesJob()
    {
        var album = await CreateAlbumAsync(isPublished: false, isPublic: false);

        var result = await _sut.UploadAsync(album.Id, new MemoryStream(TestImages.Jpeg(800, 600)), "photo.jpg", "image/jpeg");

        result.Status.ShouldBe(PhotoStatus.Processing);
        var photo = await Db.Photos.SingleAsync(x => x.Id == result.Id);
        photo.AlbumId.ShouldBe(album.Id);
        (await Db.StoredFiles.AnyAsync(x => x.Id == photo.OriginalFileId)).ShouldBeTrue();

        var job = BackgroundJobClient.EnqueuedJobs.ShouldHaveSingleItem();
        job.Type.ShouldBe(typeof(PhotoProcessingJob));
        job.Args.ShouldBe([photo.Id]);
    }

    [Fact]
    public async Task UploadAsync_RejectsNonImage()
    {
        var album = await CreateAlbumAsync(isPublished: false, isPublic: false);

        await Should.ThrowAsync<BlueValidationException>(() =>
            _sut.UploadAsync(album.Id, new MemoryStream("not an image"u8.ToArray()), "photo.jpg", "image/jpeg"));

        (await Db.Photos.AnyAsync()).ShouldBeFalse();
        BackgroundJobClient.EnqueuedJobs.ShouldBeEmpty();
    }

    [Fact]
    public async Task UploadAsync_RejectsOversizedFile()
    {
        var album = await CreateAlbumAsync(isPublished: false, isPublic: false);
        var oversized = new byte[50 * 1024 * 1024 + 1];

        await Should.ThrowAsync<BlueValidationException>(() =>
            _sut.UploadAsync(album.Id, new MemoryStream(oversized), "photo.jpg", "image/jpeg"));

        (await Db.Photos.AnyAsync()).ShouldBeFalse();
    }

    [Fact]
    public async Task UploadAsync_Throws_WhenAlbumNotFound()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() =>
            _sut.UploadAsync(Guid.NewGuid(), new MemoryStream(TestImages.Jpeg(10, 10)), "photo.jpg", "image/jpeg"));
    }

    [Fact]
    public async Task GetDetailAsync_ReturnsNeighboursInTakenAtOrder()
    {
        var album = await CreateAlbumAsync(isPublished: true, isPublic: true);
        var second = await AddPhotoAsync(album.Id, PhotoStatus.Ready, new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        var first = await AddPhotoAsync(album.Id, PhotoStatus.Ready, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        await AddPhotoAsync(album.Id, PhotoStatus.Processing, null);
        var third = await AddPhotoAsync(album.Id, PhotoStatus.Ready, new DateTime(2024, 1, 3, 0, 0, 0, DateTimeKind.Utc));

        var middle = await _sut.GetDetailAsync(second.Id);
        middle.PrevId.ShouldBe(first.Id);
        middle.NextId.ShouldBe(third.Id);
        middle.AlbumTitle.ShouldBe("Album");

        var start = await _sut.GetDetailAsync(first.Id);
        start.PrevId.ShouldBeNull();
        start.NextId.ShouldBe(second.Id);

        (await _sut.GetDetailAsync(third.Id)).NextId.ShouldBeNull();
    }

    [Fact]
    public async Task GetDetailAsync_IncrementsViewCount()
    {
        var album = await CreateAlbumAsync(isPublished: true, isPublic: true);
        var photo = await AddPhotoAsync(album.Id, PhotoStatus.Ready, DateTime.UtcNow);

        (await _sut.GetDetailAsync(photo.Id)).ViewCount.ShouldBe(1);
        (await _sut.GetDetailAsync(photo.Id)).ViewCount.ShouldBe(2);

        (await Db.Photos.AsNoTracking().SingleAsync(x => x.Id == photo.Id)).ViewCount.ShouldBe(2);
    }

    [Fact]
    public async Task GetDetailAsync_Throws_ForUnprocessedOrInvisiblePhoto()
    {
        var publicAlbum = await CreateAlbumAsync(isPublished: true, isPublic: true);
        var processing = await AddPhotoAsync(publicAlbum.Id, PhotoStatus.Processing, null);
        var privateAlbum = await CreateAlbumAsync(isPublished: true, isPublic: false);
        var privatePhoto = await AddPhotoAsync(privateAlbum.Id, PhotoStatus.Ready, DateTime.UtcNow);

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetDetailAsync(processing.Id));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetDetailAsync(privatePhoto.Id));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetDetailAsync(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(null, true, true, PhotoVariant.Thumbnail, true)]
    [InlineData(null, true, true, PhotoVariant.Display, true)]
    [InlineData(null, true, false, PhotoVariant.Thumbnail, false)]
    [InlineData(null, true, true, PhotoVariant.Original, false)]
    [InlineData(BluePermission.GalleryView, true, false, PhotoVariant.Display, true)]
    [InlineData(BluePermission.GalleryView, false, false, PhotoVariant.Display, false)]
    [InlineData(BluePermission.GalleryView, true, false, PhotoVariant.Original, false)]
    [InlineData(BluePermission.GalleryManage, false, false, PhotoVariant.Display, true)]
    [InlineData(BluePermission.GalleryManage, false, false, PhotoVariant.Original, true)]
    public async Task GetImageAsync_AppliesAccessRules(BluePermission? permission, bool isPublished, bool isPublic, PhotoVariant variant, bool allowed)
    {
        var album = await CreateAlbumAsync(isPublished, isPublic);
        var photo = await AddPhotoAsync(album.Id, PhotoStatus.Ready, DateTime.UtcNow);
        if (permission is not null)
        {
            CurrentUserPermissions.Add(permission.Value);
        }

        if (allowed)
        {
            var (metadata, content) = await _sut.GetImageAsync(photo.Id, variant);
            await content.DisposeAsync();
            var expectedFileId = variant switch
            {
                PhotoVariant.Thumbnail => photo.ThumbnailFileId,
                PhotoVariant.Display => photo.DisplayFileId,
                _ => photo.OriginalFileId
            };
            metadata.Id.ShouldBe(expectedFileId!.Value);
        }
        else
        {
            await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetImageAsync(photo.Id, variant));
        }
    }

    [Fact]
    public async Task GetImageAsync_Throws_WhenNotProcessedYet()
    {
        var album = await CreateAlbumAsync(isPublished: true, isPublic: true);
        var photo = await AddPhotoAsync(album.Id, PhotoStatus.Processing, null);
        CurrentUserPermissions.Add(BluePermission.GalleryManage);

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetImageAsync(photo.Id, PhotoVariant.Thumbnail));
    }

    [Fact]
    public async Task DeleteAsync_SoftDeletesPhoto()
    {
        var album = await CreateAlbumAsync(isPublished: true, isPublic: true);
        var photo = await AddPhotoAsync(album.Id, PhotoStatus.Ready, DateTime.UtcNow);

        await _sut.DeleteAsync(photo.Id);

        (await Db.Photos.AnyAsync(x => x.Id == photo.Id)).ShouldBeFalse();
        (await Db.Photos.IgnoreQueryFilters().SingleAsync(x => x.Id == photo.Id)).DeletedAt.ShouldNotBeNull();
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetDetailAsync(photo.Id));
    }

    [Fact]
    public async Task DeleteAsync_Throws_WhenNotFound()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.DeleteAsync(Guid.NewGuid()));
    }

    private async Task<PhotoAlbum> CreateAlbumAsync(bool isPublished, bool isPublic)
    {
        var album = new PhotoAlbum { Id = Guid.NewGuid(), Title = "Album", IsPublished = isPublished, IsPublic = isPublic };
        Db.PhotoAlbums.Add(album);
        await Db.SaveChangesAsync();
        return album;
    }

    private async Task<Photo> AddPhotoAsync(Guid albumId, PhotoStatus status, DateTime? takenAt)
    {
        var original = await _fileStorage.StoreAsync(FileCategory.PhotosFull, new MemoryStream([1]), "photo.jpg", "image/jpeg");
        var photo = new Photo
        {
            Id = Guid.NewGuid(),
            AlbumId = albumId,
            OriginalFileId = original.Id,
            Status = status,
            TakenAt = takenAt
        };

        if (status == PhotoStatus.Ready)
        {
            photo.DisplayFileId = (await _fileStorage.StoreAsync(FileCategory.PhotosFull, new MemoryStream([2]), "display.jpg", "image/jpeg")).Id;
            photo.ThumbnailFileId = (await _fileStorage.StoreAsync(FileCategory.PhotosFull, new MemoryStream([3]), "thumb.jpg", "image/jpeg")).Id;
        }

        Db.Photos.Add(photo);
        await Db.SaveChangesAsync();
        return photo;
    }
}
