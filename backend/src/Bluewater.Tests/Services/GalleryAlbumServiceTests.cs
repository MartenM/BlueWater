using Bluewater.Domain.Models.Files;
using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Services.Gallery;
using Bluewater.Domain.Models.Agenda;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Tests.TestSupport;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class GalleryAlbumServiceTests : SqliteServiceTestBase
{
    private readonly IGalleryAlbumService _sut;

    public GalleryAlbumServiceTests()
    {
        _sut = GetService<IGalleryAlbumService>();
    }

    [Theory]
    [InlineData(null, new[] { "public" })]
    [InlineData(BluePermission.GalleryView, new[] { "private", "public" })]
    [InlineData(BluePermission.GalleryManage, new[] { "draft", "private", "public" })]
    public async Task ListAsync_FiltersByCallerPermissions(BluePermission? permission, string[] expectedTitles)
    {
        await CreateAlbumAsync("draft", isPublished: false, isPublic: true);
        await CreateAlbumAsync("private", isPublished: true, isPublic: false);
        await CreateAlbumAsync("public", isPublished: true, isPublic: true);
        if (permission is not null)
        {
            CurrentUserPermissions.Add(permission.Value);
        }

        var result = await _sut.ListAsync(1, 20);

        result.Items.Select(x => x.Title).OrderBy(x => x).ShouldBe(expectedTitles);
        result.TotalCount.ShouldBe(expectedTitles.Length);
    }

    [Theory]
    [InlineData(null, false, false, false)]
    [InlineData(null, true, false, false)]
    [InlineData(null, true, true, true)]
    [InlineData(BluePermission.GalleryView, false, true, false)]
    [InlineData(BluePermission.GalleryView, true, false, true)]
    [InlineData(BluePermission.GalleryManage, false, false, true)]
    public async Task GetAsync_AppliesVisibility(BluePermission? permission, bool isPublished, bool isPublic, bool visible)
    {
        var album = await CreateAlbumAsync("Album", isPublished, isPublic);
        if (permission is not null)
        {
            CurrentUserPermissions.Add(permission.Value);
        }

        if (visible)
        {
            (await _sut.GetAsync(album.Id)).Id.ShouldBe(album.Id);
        }
        else
        {
            await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetAsync(album.Id));
        }
    }

    [Fact]
    public async Task ListAsync_CountsReadyPhotos_PicksReadyCover_AndDerivesDateFromPhotos()
    {
        var album = await CreateAlbumAsync("Album", isPublished: true, isPublic: true);
        await AddPhotoAsync(album.Id, PhotoStatus.Ready, new DateTime(2024, 5, 17, 10, 0, 0, DateTimeKind.Utc));
        await AddPhotoAsync(album.Id, PhotoStatus.Ready, new DateTime(2024, 6, 1, 10, 0, 0, DateTimeKind.Utc));
        await AddPhotoAsync(album.Id, PhotoStatus.Processing, null);

        var summary = (await _sut.ListAsync(1, 20)).Items.Single();

        summary.PhotoCount.ShouldBe(2);
        summary.Date.ShouldBe(new DateOnly(2024, 5, 17));
        summary.CoverPhotoId.ShouldNotBeNull();
        var cover = await Db.Photos.SingleAsync(x => x.Id == summary.CoverPhotoId);
        cover.Status.ShouldBe(PhotoStatus.Ready);
        summary.CoverThumbnailVersion.ShouldBe(cover.ThumbnailFileId);
    }

    [Fact]
    public async Task ListAsync_OrdersByEffectiveDateDescending_ManualDateWins()
    {
        await CreateAlbumAsync("older", isPublished: true, isPublic: true, date: new DateOnly(2023, 1, 1));
        var derived = await CreateAlbumAsync("derived", isPublished: true, isPublic: true);
        await AddPhotoAsync(derived.Id, PhotoStatus.Ready, new DateTime(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc));
        await CreateAlbumAsync("newest", isPublished: true, isPublic: true, date: new DateOnly(2025, 1, 1));

        var result = await _sut.ListAsync(1, 20);

        result.Items.Select(x => x.Title).ShouldBe(["newest", "derived", "older"]);
    }

    [Fact]
    public async Task GetAsync_HidesUnprocessedPhotos_ExceptForManagers()
    {
        var album = await CreateAlbumAsync("Album", isPublished: true, isPublic: true);
        await AddPhotoAsync(album.Id, PhotoStatus.Ready, DateTime.UtcNow);
        await AddPhotoAsync(album.Id, PhotoStatus.Processing, null);
        await AddPhotoAsync(album.Id, PhotoStatus.Failed, null);

        (await _sut.GetAsync(album.Id)).Photos.Count.ShouldBe(1);

        CurrentUserPermissions.Add(BluePermission.GalleryManage);
        (await _sut.GetAsync(album.Id)).Photos.Count.ShouldBe(3);
    }

    [Fact]
    public async Task CreateAsync_CreatesDraftAlbum()
    {
        CurrentUserPermissions.Add(BluePermission.GalleryManage);

        var created = await _sut.CreateAsync(new UpsertAlbumRequest("Zomerkamp", new DateOnly(2024, 7, 1), false));

        created.IsPublished.ShouldBeFalse();
        created.IsPublic.ShouldBeFalse();
        var saved = await Db.PhotoAlbums.SingleAsync(x => x.Id == created.Id);
        saved.Title.ShouldBe("Zomerkamp");
        saved.Date.ShouldBe(new DateOnly(2024, 7, 1));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task CreateAsync_RejectsMissingTitle(string title)
    {
        await Should.ThrowAsync<ValidationException>(() => _sut.CreateAsync(new UpsertAlbumRequest(title, null, false)));
    }

    [Fact]
    public async Task CreateAsync_RejectsTooLongTitle()
    {
        await Should.ThrowAsync<ValidationException>(() => _sut.CreateAsync(new UpsertAlbumRequest(new string('a', 201), null, false)));
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFields()
    {
        var album = await CreateAlbumAsync("Old", isPublished: false, isPublic: false);
        CurrentUserPermissions.Add(BluePermission.GalleryManage);

        var updated = await _sut.UpdateAsync(album.Id, new UpsertAlbumRequest("New", new DateOnly(2024, 1, 2), true));

        updated.Title.ShouldBe("New");
        updated.Date.ShouldBe(new DateOnly(2024, 1, 2));
        updated.IsPublic.ShouldBeTrue();
    }

    [Fact]
    public async Task UpdateAsync_Throws_WhenNotFound()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.UpdateAsync(Guid.NewGuid(), new UpsertAlbumRequest("Title", null, false)));
    }

    [Fact]
    public async Task PublishAndUnpublish_ToggleIsPublished()
    {
        var album = await CreateAlbumAsync("Album", isPublished: false, isPublic: false);

        await _sut.PublishAsync(album.Id);
        (await Db.PhotoAlbums.AsNoTracking().SingleAsync(x => x.Id == album.Id)).IsPublished.ShouldBeTrue();

        await _sut.UnpublishAsync(album.Id);
        (await Db.PhotoAlbums.AsNoTracking().SingleAsync(x => x.Id == album.Id)).IsPublished.ShouldBeFalse();
    }

    [Fact]
    public async Task DeleteAsync_SoftDeletesAlbum_AndHidesItsPhotos()
    {
        var album = await CreateAlbumAsync("Album", isPublished: true, isPublic: true);
        var photo = await AddPhotoAsync(album.Id, PhotoStatus.Ready, DateTime.UtcNow);

        await _sut.DeleteAsync(album.Id);

        (await Db.PhotoAlbums.AnyAsync(x => x.Id == album.Id)).ShouldBeFalse();
        (await Db.PhotoAlbums.IgnoreQueryFilters().SingleAsync(x => x.Id == album.Id)).DeletedAt.ShouldNotBeNull();
        (await Db.Photos.AnyAsync(x => x.Id == photo.Id)).ShouldBeFalse();
    }

    [Fact]
    public async Task ReprocessAsync_MarksPhotosProcessing_AndEnqueuesJobs()
    {
        var album = await CreateAlbumAsync("Album", isPublished: true, isPublic: true);
        await AddPhotoAsync(album.Id, PhotoStatus.Ready, DateTime.UtcNow);
        await AddPhotoAsync(album.Id, PhotoStatus.Failed, null);

        await _sut.ReprocessAsync(album.Id);

        (await Db.Photos.AsNoTracking().Where(x => x.AlbumId == album.Id).Select(x => x.Status).ToListAsync())
            .ShouldAllBe(x => x == PhotoStatus.Processing);
        BackgroundJobClient.EnqueuedJobs.Count(x => x.Type == typeof(PhotoProcessingJob)).ShouldBe(2);
    }

    [Fact]
    public async Task ListAsync_FiltersByAgendaItem_AndStillAppliesVisibility()
    {
        var agendaItem = await CreateAgendaItemAsync("Regatta");
        var linkedPublic = await CreateAlbumAsync("linked public", isPublished: true, isPublic: true);
        var linkedPrivate = await CreateAlbumAsync("linked private", isPublished: true, isPublic: false);
        await CreateAlbumAsync("unlinked", isPublished: true, isPublic: true);
        linkedPublic.AgendaItemId = agendaItem.Id;
        linkedPrivate.AgendaItemId = agendaItem.Id;
        await Db.SaveChangesAsync();

        var anonymous = await _sut.ListAsync(1, 20, agendaItem.Id);
        anonymous.Items.Select(x => x.Title).ShouldBe(["linked public"]);
        anonymous.Items.Single().AgendaItemId.ShouldBe(agendaItem.Id);
        anonymous.Items.Single().AgendaItemTitle.ShouldBe("Regatta");

        CurrentUserPermissions.Add(BluePermission.GalleryView);
        var member = await _sut.ListAsync(1, 20, agendaItem.Id);
        member.Items.Select(x => x.Title).OrderBy(x => x).ShouldBe(["linked private", "linked public"]);
    }

    [Fact]
    public async Task CreateAsync_LinksAgendaItem_AndGetAsyncReturnsIt()
    {
        CurrentUserPermissions.Add(BluePermission.GalleryManage);
        var agendaItem = await CreateAgendaItemAsync("Regatta");

        var created = await _sut.CreateAsync(new UpsertAlbumRequest("Album", null, false, agendaItem.Id));

        created.AgendaItemId.ShouldBe(agendaItem.Id);
        created.AgendaItemTitle.ShouldBe("Regatta");
        created.AgendaItemDate.ShouldBe(agendaItem.Date);
        (await Db.PhotoAlbums.SingleAsync(x => x.Id == created.Id)).AgendaItemId.ShouldBe(agendaItem.Id);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAgendaItemDoesNotExist()
    {
        await Should.ThrowAsync<ValidationException>(() =>
            _sut.CreateAsync(new UpsertAlbumRequest("Album", null, false, Guid.NewGuid())));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAgendaItemIsSoftDeleted()
    {
        var agendaItem = await CreateAgendaItemAsync("Deleted");
        Db.AgendaItems.Remove(agendaItem);
        await Db.SaveChangesAsync();

        await Should.ThrowAsync<ValidationException>(() =>
            _sut.CreateAsync(new UpsertAlbumRequest("Album", null, false, agendaItem.Id)));
    }

    [Fact]
    public async Task SoftDeletedAgendaItem_IsTreatedAsNoLink()
    {
        CurrentUserPermissions.Add(BluePermission.GalleryManage);
        var agendaItem = await CreateAgendaItemAsync("Regatta");
        var album = await _sut.CreateAsync(new UpsertAlbumRequest("Album", null, false, agendaItem.Id));
        Db.AgendaItems.Remove(agendaItem);
        await Db.SaveChangesAsync();

        var summary = (await _sut.ListAsync(1, 20)).Items.Single();
        summary.AgendaItemId.ShouldBeNull();
        summary.AgendaItemTitle.ShouldBeNull();

        var dto = await _sut.GetAsync(album.Id);
        dto.AgendaItemId.ShouldBeNull();
        dto.AgendaItemTitle.ShouldBeNull();
    }

    private async Task<AgendaItem> CreateAgendaItemAsync(string title)
    {
        var item = new AgendaItem { Id = Guid.NewGuid(), Date = new DateOnly(2026, 6, 1), Title = title, Description = "Description" };
        Db.AgendaItems.Add(item);
        await Db.SaveChangesAsync();
        return item;
    }

    private async Task<PhotoAlbum> CreateAlbumAsync(string title, bool isPublished, bool isPublic, DateOnly? date = null)
    {
        var album = new PhotoAlbum { Id = Guid.NewGuid(), Title = title, IsPublished = isPublished, IsPublic = isPublic, Date = date };
        Db.PhotoAlbums.Add(album);
        await Db.SaveChangesAsync();
        return album;
    }

    private async Task<Photo> AddPhotoAsync(Guid albumId, PhotoStatus status, DateTime? takenAt)
    {
        var fileStorage = GetService<Bluewater.Infra.Services.Abstractions.IFileStorageService>();
        var original = await fileStorage.StoreAsync(FileCategory.PhotosFull, new MemoryStream([1, 2, 3]), "photo.jpg", "image/jpeg");
        Guid? thumbnailId = null;
        if (status == PhotoStatus.Ready)
        {
            thumbnailId = (await fileStorage.StoreAsync(FileCategory.PhotosFull, new MemoryStream([4, 5, 6]), "thumb.jpg", "image/jpeg")).Id;
        }

        var photo = new Photo
        {
            Id = Guid.NewGuid(),
            AlbumId = albumId,
            OriginalFileId = original.Id,
            ThumbnailFileId = thumbnailId,
            DisplayFileId = thumbnailId,
            Status = status,
            TakenAt = takenAt
        };
        Db.Photos.Add(photo);
        await Db.SaveChangesAsync();
        return photo;
    }
}
