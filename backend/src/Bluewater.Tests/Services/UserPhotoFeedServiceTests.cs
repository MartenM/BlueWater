using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Tests.TestSupport;

namespace Bluewater.Tests.Services;

public class UserPhotoFeedServiceTests : SqliteServiceTestBase
{
    private readonly IUserPhotoFeedService _sut;

    public UserPhotoFeedServiceTests()
    {
        _sut = GetService<IUserPhotoFeedService>();
        CurrentUserPermissions.Add(BluePermission.GalleryView);
    }

    [Fact]
    public async Task GetAsync_OnlyIncludesApprovedTags()
    {
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "de Vries");
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        var approved = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        var pending = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        var rejected = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        var removed = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        await GalleryTestData.AddTagAsync(Db, approved.Id, member.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTagAsync(Db, pending.Id, member.Id, ModerationStatus.Pending);
        await GalleryTestData.AddTagAsync(Db, rejected.Id, member.Id, ModerationStatus.Rejected);
        var removedTag = await GalleryTestData.AddTagAsync(Db, removed.Id, member.Id, ModerationStatus.Approved);
        Db.PhotoTags.Remove(removedTag);
        await Db.SaveChangesAsync();

        var result = await _sut.GetAsync(member.Id, 1, 20);

        result.TotalPhotos.ShouldBe(1);
        result.Photos.Items.Select(x => x.Id).ShouldBe([approved.Id]);
        result.Photos.Items[0].AlbumTitle.ShouldBe(album.Title);
        result.Photos.Items[0].ThumbnailVersion.ShouldBe(approved.ThumbnailFileId);
    }

    [Fact]
    public async Task GetAsync_IncludesApprovedTitle()
    {
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "de Vries");
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        var photo = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTitleAsync(Db, photo.Id, "Voorgesteld", ModerationStatus.Pending);
        await GalleryTestData.AddTitleAsync(Db, photo.Id, "Goedgekeurd", ModerationStatus.Approved);

        var result = await _sut.GetAsync(member.Id, 1, 20);

        result.Photos.Items.Single().ApprovedTitle.ShouldBe("Goedgekeurd");
    }

    [Fact]
    public async Task GetAsync_FiltersByViewerVisibility()
    {
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "de Vries");
        var draft = await GalleryTestData.CreateAlbumAsync(Db, isPublished: false);
        var membersOnly = await GalleryTestData.CreateAlbumAsync(Db, isPublished: true, isPublic: false);
        var draftPhoto = await GalleryTestData.CreatePhotoAsync(Db, draft.Id);
        var membersPhoto = await GalleryTestData.CreatePhotoAsync(Db, membersOnly.Id);
        await GalleryTestData.AddTagAsync(Db, draftPhoto.Id, member.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTagAsync(Db, membersPhoto.Id, member.Id, ModerationStatus.Approved);

        var asViewer = await _sut.GetAsync(member.Id, 1, 20);
        asViewer.Photos.Items.Select(x => x.Id).ShouldBe([membersPhoto.Id]);

        CurrentUserPermissions.Add(BluePermission.GalleryManage);
        var asManager = await _sut.GetAsync(member.Id, 1, 20);
        asManager.TotalPhotos.ShouldBe(2);

        CurrentUserPermissions.Clear();
        CurrentUserPermissions.Add(BluePermission.GalleryModerate);
        var asModeratorOnly = await _sut.GetAsync(member.Id, 1, 20);
        asModeratorOnly.TotalPhotos.ShouldBe(0);
    }

    [Fact]
    public async Task GetAsync_ExcludesDeletedAndUnprocessedPhotos()
    {
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "de Vries");
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        var deleted = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        var processing = await GalleryTestData.CreatePhotoAsync(Db, album.Id, PhotoStatus.Processing);
        await GalleryTestData.AddTagAsync(Db, deleted.Id, member.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTagAsync(Db, processing.Id, member.Id, ModerationStatus.Approved);
        Db.Photos.Remove(deleted);
        await Db.SaveChangesAsync();

        var result = await _sut.GetAsync(member.Id, 1, 20);

        result.TotalPhotos.ShouldBe(0);
    }

    [Fact]
    public async Task GetAsync_CountsDistinctCoAppearingPeople_ExcludingMember()
    {
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "de Vries");
        var bob = await GalleryTestData.CreateMemberAsync(Db, "Bob", "Jansen");
        var carla = await GalleryTestData.CreateMemberAsync(Db, "Carla", "Smit");
        var dirk = await GalleryTestData.CreateMemberAsync(Db, "Dirk", "Bakker");
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        var first = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        var second = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        var notMine = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        await GalleryTestData.AddTagAsync(Db, first.Id, member.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTagAsync(Db, second.Id, member.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTagAsync(Db, first.Id, bob.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTagAsync(Db, second.Id, bob.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTagAsync(Db, second.Id, carla.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTagAsync(Db, second.Id, dirk.Id, ModerationStatus.Pending);
        await GalleryTestData.AddTagAsync(Db, notMine.Id, dirk.Id, ModerationStatus.Approved);

        var result = await _sut.GetAsync(member.Id, 1, 20);

        result.TotalPhotos.ShouldBe(2);
        result.CoAppearingPeopleCount.ShouldBe(2);
    }

    [Fact]
    public async Task GetAsync_PagesNewestFirst()
    {
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "de Vries");
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        for (var i = 0; i < 3; i++)
        {
            var photo = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
            photo.TakenAt = new DateTime(2026, 1, 1 + i, 0, 0, 0, DateTimeKind.Utc);
            await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Approved);
        }

        var result = await _sut.GetAsync(member.Id, 2, 2);

        result.TotalPhotos.ShouldBe(3);
        result.Photos.TotalCount.ShouldBe(3);
        result.Photos.Items.Count.ShouldBe(1);
        result.Photos.Items[0].TakenAt.ShouldBe(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task GetAsync_Throws_WhenUserUnknown()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetAsync(Guid.NewGuid(), 1, 20));
    }

    [Fact]
    public async Task GetRandomAsync_ReturnsTaggedPhoto()
    {
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "de Vries");
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        var photo = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Approved);

        var result = await _sut.GetRandomAsync(member.Id);

        result.Photo.ShouldNotBeNull().Id.ShouldBe(photo.Id);
    }

    [Fact]
    public async Task GetRandomAsync_ReturnsNullPhoto_WhenNotTagged()
    {
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "de Vries");

        var result = await _sut.GetRandomAsync(member.Id);

        result.Photo.ShouldBeNull();
    }

    [Fact]
    public async Task GetRandomAsync_Throws_WhenUserUnknown()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetRandomAsync(Guid.NewGuid()));
    }
}
