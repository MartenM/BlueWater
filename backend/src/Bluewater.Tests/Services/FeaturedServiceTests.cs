using Bluewater.Core.Dto.Featured;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Agenda;
using Bluewater.Domain.Models.Clusters;
using Bluewater.Domain.Models.Featured;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Domain.Models.News;
using Bluewater.Domain.Models.Signup;
using Bluewater.Tests.TestSupport;
using FluentValidation;
using ImageMagick;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class FeaturedServiceTests : SqliteServiceTestBase
{
    private readonly IFeaturedService _sut;

    public FeaturedServiceTests()
    {
        _sut = GetService<IFeaturedService>();
    }

    // -------------------------------------------------------------------------
    // Pins
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetBlockAsync_ReturnsActivePins_InSortOrder_SkippingScheduledAndExpired()
    {
        var first = await CreateNewsAsync("First");
        var second = await CreateNewsAsync("Second");
        var scheduled = await CreateNewsAsync("Scheduled");
        var expired = await CreateNewsAsync("Expired");
        await AddPinAsync(FeaturedContentType.NewsPost, second.Id, sortOrder: 2, expiresAt: DateTime.UtcNow.AddDays(1));
        await AddPinAsync(FeaturedContentType.NewsPost, first.Id, sortOrder: 1, startsAt: DateTime.UtcNow.AddDays(-1));
        await AddPinAsync(FeaturedContentType.NewsPost, scheduled.Id, startsAt: DateTime.UtcNow.AddDays(1));
        await AddPinAsync(FeaturedContentType.NewsPost, expired.Id, expiresAt: DateTime.UtcNow.AddMinutes(-1));

        var result = await _sut.GetBlockAsync();

        result.IsPinned.ShouldBeTrue();
        result.Items.Select(x => x.Title).ShouldBe(["First", "Second"]);
        result.Items[0].Href.ShouldBe($"/news/{first.Id}");
        result.Items[0].PinId.ShouldNotBeNull();
    }

    [Fact]
    public async Task GetBlockAsync_HidesMembersOnlyNewsPin_FromAnonymous_AndFallsBackToCarousel()
    {
        var post = await CreateNewsAsync("Leden", membersOnly: true);
        await AddPinAsync(FeaturedContentType.NewsPost, post.Id);
        var agenda = await CreateAgendaItemAsync("Regatta", DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3));

        var anonymous = await _sut.GetBlockAsync();

        anonymous.IsPinned.ShouldBeFalse();
        anonymous.Items.Select(x => x.ContentId).ShouldBe([agenda.Id]);

        CurrentUserPermissions.Add(BluePermission.NewsView);
        var member = await _sut.GetBlockAsync();

        member.IsPinned.ShouldBeTrue();
        member.Items.Single().ContentId.ShouldBe(post.Id);
    }

    [Fact]
    public async Task GetBlockAsync_PrivateAlbumPin_IsOnlyShownWithGalleryView()
    {
        var album = await CreateAlbumAsync("Privé", isPublic: false);
        await AddPinAsync(FeaturedContentType.PhotoAlbum, album.Id);

        (await _sut.GetBlockAsync()).IsPinned.ShouldBeFalse();

        CurrentUserPermissions.Add(BluePermission.GalleryView);
        var result = await _sut.GetBlockAsync();

        result.IsPinned.ShouldBeTrue();
        result.Items.Single().Href.ShouldBe($"/gallery/{album.Id}");
    }

    [Fact]
    public async Task GetBlockAsync_DraftAlbumPin_IsNeverShown_EvenToGalleryManagers()
    {
        var album = await CreateAlbumAsync("Concept", isPublic: true, isPublished: false);
        await AddPinAsync(FeaturedContentType.PhotoAlbum, album.Id);
        CurrentUserPermissions.Add(BluePermission.GalleryManage);

        (await _sut.GetBlockAsync()).IsPinned.ShouldBeFalse();
    }

    [Fact]
    public async Task GetBlockAsync_UsesCustomThumbnail_OverAlbumCover()
    {
        var withCover = await CreateAlbumAsync("Met cover", isPublic: true);
        var photo = await GalleryTestData.CreatePhotoAsync(Db, withCover.Id);
        var withThumbnail = await CreateAlbumAsync("Met eigen afbeelding", isPublic: true);
        await GalleryTestData.CreatePhotoAsync(Db, withThumbnail.Id);
        await AddPinAsync(FeaturedContentType.PhotoAlbum, withCover.Id, sortOrder: 0);
        var pin = await AddPinAsync(FeaturedContentType.PhotoAlbum, withThumbnail.Id, sortOrder: 1);
        CurrentUserPermissions.Add(BluePermission.FeaturedManage);
        var updated = await _sut.SetThumbnailAsync(pin.Id, new MemoryStream(TestImages.Jpeg(200, 100)), "cover.jpg", "image/jpeg");
        CurrentUserPermissions.Clear();

        var result = await _sut.GetBlockAsync();

        result.Items[0].ImageUrl.ShouldBe($"/api/gallery/photos/{photo.Id}/display?v={photo.DisplayFileId}");
        result.Items[1].ImageUrl.ShouldBe(updated.ThumbnailUrl);
        result.Items[1].ImageUrl.ShouldStartWith($"/api/featured/pins/{pin.Id}/thumbnail?v=");
    }

    // -------------------------------------------------------------------------
    // Automatic carousel
    // -------------------------------------------------------------------------

    [Fact]
    public async Task GetBlockAsync_Carousel_ForAnonymous_ShowsPublicAlbumsAndUpcomingAgenda_ButNoSignups()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var publicAlbum = await CreateAlbumWithPhotoAsync("Publiek", isPublic: true);
        await CreateAlbumWithPhotoAsync("Privé", isPublic: false);
        await CreateAlbumWithPhotoAsync("Concept", isPublic: true, isPublished: false);
        await CreateAlbumAsync("Leeg", isPublic: true);
        var upcoming = await CreateAgendaItemAsync("Straks", today.AddDays(2));
        await CreateAgendaItemAsync("Geweest", today.AddDays(-2));
        var cluster = await CreateClusterAsync();
        await CreateSignupAsync("Open", cluster.Id, endDate: null);

        var result = await _sut.GetBlockAsync();

        result.IsPinned.ShouldBeFalse();
        result.Items.Select(x => x.ContentId).ShouldBe([publicAlbum.Id, upcoming.Id]);
        result.Items[0].ImageUrl.ShouldNotBeNull();
    }

    [Fact]
    public async Task GetBlockAsync_Carousel_ForMember_AlsoShowsPrivateAlbums_AndOpenSignupsOfTheirClusters()
    {
        var season = await CreateCurrentSeasonAsync();
        var user = await CreateUserAsync();
        var myCluster = await CreateClusterAsync();
        var otherCluster = await CreateClusterAsync();
        await AddUserToClusterAsync(user.Id, myCluster.Id, season.Id);
        var privateAlbum = await CreateAlbumWithPhotoAsync("Privé", isPublic: false);
        var open = await CreateSignupAsync("Open", myCluster.Id, endDate: DateTime.UtcNow.AddDays(3));
        await CreateSignupAsync("Gesloten", myCluster.Id, endDate: DateTime.UtcNow.AddDays(-1));
        await CreateSignupAsync("Andere cluster", otherCluster.Id, endDate: null);

        CurrentServiceUserId = user.Id;
        CurrentUserPermissions.Add(BluePermission.GalleryView);
        CurrentUserPermissions.Add(BluePermission.SignupView);
        var result = await _sut.GetBlockAsync();

        result.Items.Select(x => x.ContentId).ShouldBe([privateAlbum.Id, open.Id]);
        result.Items[1].Type.ShouldBe(FeaturedContentType.Signup);
        result.Items[1].Href.ShouldBe($"/signup/{open.Id}");
    }

    [Fact]
    public async Task GetBlockAsync_Carousel_InterleavesSources_AndCapsTheItemCount()
    {
        var season = await CreateCurrentSeasonAsync();
        var user = await CreateUserAsync();
        var cluster = await CreateClusterAsync();
        await AddUserToClusterAsync(user.Id, cluster.Id, season.Id);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        for (var i = 0; i < 4; i++)
        {
            await CreateAlbumWithPhotoAsync($"Album {i}", isPublic: true, date: today.AddDays(-i));
            await CreateSignupAsync($"Signup {i}", cluster.Id, endDate: null);
            await CreateAgendaItemAsync($"Agenda {i}", today.AddDays(i + 1));
        }

        CurrentServiceUserId = user.Id;
        CurrentUserPermissions.Add(BluePermission.SignupView);
        var result = await _sut.GetBlockAsync();

        result.Items.Count.ShouldBe(6);
        result.Items.Select(x => x.Type).ShouldBe([
            FeaturedContentType.PhotoAlbum, FeaturedContentType.Signup, FeaturedContentType.AgendaItem,
            FeaturedContentType.PhotoAlbum, FeaturedContentType.Signup, FeaturedContentType.AgendaItem
        ]);
        result.Items[0].Title.ShouldBe("Album 0");
        result.Items[2].Title.ShouldBe("Agenda 0");
    }

    [Fact]
    public async Task GetBlockAsync_ReturnsEmptyBlock_WhenThereIsNothingToShow()
    {
        var result = await _sut.GetBlockAsync();

        result.IsPinned.ShouldBeFalse();
        result.Items.ShouldBeEmpty();
    }

    // -------------------------------------------------------------------------
    // Management
    // -------------------------------------------------------------------------

    [Fact]
    public async Task CreatePinAsync_StoresPin_AndReportsStatusAndTitle()
    {
        var post = await CreateNewsAsync("Open dag", membersOnly: true);

        var result = await _sut.CreatePinAsync(new UpsertFeaturedPinRequest(
            FeaturedContentType.NewsPost, post.Id, DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(10), 3));

        result.ContentTitle.ShouldBe("Open dag");
        result.Status.ShouldBe(FeaturedPinStatus.Scheduled);
        result.SortOrder.ShouldBe(3);
        result.ThumbnailUrl.ShouldBeNull();
        (await Db.FeaturedItems.SingleAsync()).ContentId.ShouldBe(post.Id);
    }

    [Fact]
    public async Task ListPinsAsync_ReportsStatuses_AndNullTitleForDeletedContent()
    {
        var active = await CreateNewsAsync("Actief");
        var expired = await CreateNewsAsync("Verlopen");
        var deleted = await CreateNewsAsync("Weg");
        await AddPinAsync(FeaturedContentType.NewsPost, active.Id, sortOrder: 0);
        await AddPinAsync(FeaturedContentType.NewsPost, expired.Id, sortOrder: 1, expiresAt: DateTime.UtcNow.AddDays(-1));
        await AddPinAsync(FeaturedContentType.NewsPost, deleted.Id, sortOrder: 2);
        Db.NewsPosts.Remove(deleted);
        await Db.SaveChangesAsync();

        var result = await _sut.ListPinsAsync();

        result.Select(x => x.Status).ShouldBe([FeaturedPinStatus.Active, FeaturedPinStatus.Expired, FeaturedPinStatus.Active]);
        result.Select(x => x.ContentTitle).ShouldBe(["Actief", "Verlopen", null]);
    }

    [Fact]
    public async Task CreatePinAsync_Throws_WhenContentDoesNotExist()
    {
        await Should.ThrowAsync<ValidationException>(() => _sut.CreatePinAsync(
            new UpsertFeaturedPinRequest(FeaturedContentType.PhotoAlbum, Guid.NewGuid(), null, null, 0)));
    }

    [Fact]
    public async Task CreatePinAsync_Throws_WhenContentIdBelongsToAnotherType()
    {
        var post = await CreateNewsAsync("Nieuws");

        await Should.ThrowAsync<ValidationException>(() => _sut.CreatePinAsync(
            new UpsertFeaturedPinRequest(FeaturedContentType.AgendaItem, post.Id, null, null, 0)));
    }

    [Fact]
    public async Task CreatePinAsync_Throws_WhenExpiryIsNotAfterStart()
    {
        var post = await CreateNewsAsync("Nieuws");
        var start = DateTime.UtcNow.AddDays(2);

        await Should.ThrowAsync<ValidationException>(() => _sut.CreatePinAsync(
            new UpsertFeaturedPinRequest(FeaturedContentType.NewsPost, post.Id, start, start.AddDays(-1), 0)));
    }

    [Fact]
    public async Task CreatePinAsync_Throws_WhenSortOrderIsNegative()
    {
        var post = await CreateNewsAsync("Nieuws");

        await Should.ThrowAsync<ValidationException>(() => _sut.CreatePinAsync(
            new UpsertFeaturedPinRequest(FeaturedContentType.NewsPost, post.Id, null, null, -1)));
    }

    [Fact]
    public async Task UpdatePinAsync_ChangesPin()
    {
        var post = await CreateNewsAsync("Nieuws");
        var agenda = await CreateAgendaItemAsync("Regatta", DateOnly.FromDateTime(DateTime.UtcNow));
        var pin = await AddPinAsync(FeaturedContentType.NewsPost, post.Id);

        var result = await _sut.UpdatePinAsync(pin.Id, new UpsertFeaturedPinRequest(
            FeaturedContentType.AgendaItem, agenda.Id, null, DateTime.UtcNow.AddDays(-1), 5));

        result.ContentType.ShouldBe(FeaturedContentType.AgendaItem);
        result.ContentTitle.ShouldBe("Regatta");
        result.Status.ShouldBe(FeaturedPinStatus.Expired);
    }

    [Fact]
    public async Task UpdatePinAsync_Throws_WhenPinDoesNotExist()
    {
        var post = await CreateNewsAsync("Nieuws");

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.UpdatePinAsync(
            Guid.NewGuid(), new UpsertFeaturedPinRequest(FeaturedContentType.NewsPost, post.Id, null, null, 0)));
    }

    [Fact]
    public async Task DeletePinAsync_SoftDeletesPin_AndRemovesItsThumbnail()
    {
        var post = await CreateNewsAsync("Nieuws");
        var pin = await AddPinAsync(FeaturedContentType.NewsPost, post.Id);
        await _sut.SetThumbnailAsync(pin.Id, new MemoryStream(TestImages.Jpeg(100, 100)), "a.jpg", "image/jpeg");
        var fileId = (await Db.FeaturedItems.AsNoTracking().SingleAsync()).ThumbnailFileId!.Value;

        await _sut.DeletePinAsync(pin.Id);

        (await Db.FeaturedItems.CountAsync()).ShouldBe(0);
        (await Db.FeaturedItems.IgnoreQueryFilters().SingleAsync()).DeletedAt.ShouldNotBeNull();
        (await Db.StoredFiles.AnyAsync(x => x.Id == fileId)).ShouldBeFalse();
        (await _sut.GetBlockAsync()).IsPinned.ShouldBeFalse();
    }

    [Fact]
    public async Task DeletePinAsync_Throws_WhenPinDoesNotExist()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.DeletePinAsync(Guid.NewGuid()));
    }

    // -------------------------------------------------------------------------
    // Thumbnails
    // -------------------------------------------------------------------------

    [Fact]
    public async Task SetThumbnailAsync_ReplacesImage_AndDeletesTheOldFile()
    {
        var post = await CreateNewsAsync("Nieuws");
        var pin = await AddPinAsync(FeaturedContentType.NewsPost, post.Id);

        await _sut.SetThumbnailAsync(pin.Id, new MemoryStream(TestImages.Png(100, 50, MagickColors.Blue)), "a.png", "image/png");
        var firstFileId = (await Db.FeaturedItems.AsNoTracking().SingleAsync()).ThumbnailFileId!.Value;
        var second = await _sut.SetThumbnailAsync(pin.Id, new MemoryStream(TestImages.Jpeg(100, 50)), "b.jpg", "image/jpeg");
        var secondFileId = (await Db.FeaturedItems.AsNoTracking().SingleAsync()).ThumbnailFileId!.Value;

        secondFileId.ShouldNotBe(firstFileId);
        second.ThumbnailUrl.ShouldBe($"/api/featured/pins/{pin.Id}/thumbnail?v={secondFileId}");
        (await Db.StoredFiles.AnyAsync(x => x.Id == firstFileId)).ShouldBeFalse();
    }

    [Fact]
    public async Task SetThumbnailAsync_Throws_WhenFileIsNotAnImage()
    {
        var post = await CreateNewsAsync("Nieuws");
        var pin = await AddPinAsync(FeaturedContentType.NewsPost, post.Id);

        await Should.ThrowAsync<BlueValidationException>(() => _sut.SetThumbnailAsync(
            pin.Id, new MemoryStream("not an image"u8.ToArray()), "a.jpg", "image/jpeg"));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.SetThumbnailAsync(
            pin.Id, new MemoryStream(TestImages.Jpeg(10, 10)), "a.gif", "image/gif"));
    }

    [Fact]
    public async Task ClearThumbnailAsync_RemovesImage()
    {
        var post = await CreateNewsAsync("Nieuws");
        var pin = await AddPinAsync(FeaturedContentType.NewsPost, post.Id);
        await _sut.SetThumbnailAsync(pin.Id, new MemoryStream(TestImages.Jpeg(100, 100)), "a.jpg", "image/jpeg");
        var fileId = (await Db.FeaturedItems.AsNoTracking().SingleAsync()).ThumbnailFileId!.Value;

        var result = await _sut.ClearThumbnailAsync(pin.Id);

        result.ThumbnailUrl.ShouldBeNull();
        (await Db.StoredFiles.AnyAsync(x => x.Id == fileId)).ShouldBeFalse();
    }

    [Fact]
    public async Task GetThumbnailAsync_IsNotFound_WhenCallerCannotSeeTheContent_UnlessManager()
    {
        var post = await CreateNewsAsync("Leden", membersOnly: true);
        var pin = await AddPinAsync(FeaturedContentType.NewsPost, post.Id);
        await _sut.SetThumbnailAsync(pin.Id, new MemoryStream(TestImages.Jpeg(100, 100)), "a.jpg", "image/jpeg");

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetThumbnailAsync(pin.Id));

        CurrentUserPermissions.Add(BluePermission.FeaturedManage);
        var (metadata, content) = await _sut.GetThumbnailAsync(pin.Id);
        await using (content)
        {
            metadata.ContentType.ShouldBe("image/jpeg");
        }
    }

    // -------------------------------------------------------------------------
    // Fixtures
    // -------------------------------------------------------------------------

    private async Task<FeaturedItem> AddPinAsync(
        FeaturedContentType type, Guid contentId, int sortOrder = 0, DateTime? startsAt = null, DateTime? expiresAt = null)
    {
        var pin = new FeaturedItem
        {
            Id = Guid.NewGuid(),
            ContentType = type,
            ContentId = contentId,
            SortOrder = sortOrder,
            StartsAt = startsAt,
            ExpiresAt = expiresAt
        };
        Db.FeaturedItems.Add(pin);
        await Db.SaveChangesAsync();
        return pin;
    }

    private async Task<NewsPost> CreateNewsAsync(string title, bool membersOnly = false)
    {
        var post = new NewsPost { Id = Guid.NewGuid(), Title = title, ShortText = "Tekst", MembersOnly = membersOnly };
        Db.NewsPosts.Add(post);
        await Db.SaveChangesAsync();
        return post;
    }

    private async Task<AgendaItem> CreateAgendaItemAsync(string title, DateOnly date)
    {
        var item = new AgendaItem { Id = Guid.NewGuid(), Title = title, Date = date, Description = "Omschrijving" };
        Db.AgendaItems.Add(item);
        await Db.SaveChangesAsync();
        return item;
    }

    private async Task<PhotoAlbum> CreateAlbumAsync(string title, bool isPublic, bool isPublished = true, DateOnly? date = null)
    {
        var album = new PhotoAlbum { Id = Guid.NewGuid(), Title = title, IsPublic = isPublic, IsPublished = isPublished, Date = date };
        Db.PhotoAlbums.Add(album);
        await Db.SaveChangesAsync();
        return album;
    }

    private async Task<PhotoAlbum> CreateAlbumWithPhotoAsync(string title, bool isPublic, bool isPublished = true, DateOnly? date = null)
    {
        var album = await CreateAlbumAsync(title, isPublic, isPublished, date);
        await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        return album;
    }

    private async Task<Signup> CreateSignupAsync(string title, Guid clusterId, DateTime? endDate)
    {
        var category = await Db.SignupCategories.FirstOrDefaultAsync();
        if (category is null)
        {
            category = new SignupCategory { Id = Guid.NewGuid(), Title = "Activiteiten" };
            Db.SignupCategories.Add(category);
        }

        var signup = new Signup
        {
            Id = Guid.NewGuid(),
            Title = title,
            CategoryId = category.Id,
            EndDate = endDate,
            Clusters = [new SignupCluster { MemberClusterId = clusterId }]
        };
        Db.Signups.Add(signup);
        await Db.SaveChangesAsync();
        return signup;
    }

    private async Task<MemberCluster> CreateClusterAsync()
    {
        var cluster = new MemberCluster { Id = Guid.NewGuid(), Name = $"Cluster-{Guid.NewGuid():N}", Description = "" };
        Db.MemberClusters.Add(cluster);
        await Db.SaveChangesAsync();
        return cluster;
    }

    private async Task AddUserToClusterAsync(Guid userId, Guid clusterId, Guid seasonId)
    {
        var category = new UserGroupCategory { Id = Guid.NewGuid(), Name = $"Cat-{Guid.NewGuid():N}", Description = "" };
        var group = new UserGroup { Id = Guid.NewGuid(), Name = $"Grp-{Guid.NewGuid():N}", Description = "", UserGroupCategoryId = category.Id };
        var instance = new UserGroupInstance { Id = Guid.NewGuid(), UserGroupId = group.Id, SeasonId = seasonId };

        Db.UserGroupCategories.Add(category);
        Db.UserGroups.Add(group);
        Db.UserGroupInstances.Add(instance);
        Db.UserGroupInstanceMembers.Add(new UserGroupInstanceMember { UserGroupInstanceId = instance.Id, UserId = userId });
        Db.MemberClusterCriteria.Add(new MemberClusterCriterion
        {
            Id = Guid.NewGuid(),
            MemberClusterId = clusterId,
            Type = ClusterCriterionType.GroupCategory,
            UserGroupCategoryId = category.Id
        });
        await Db.SaveChangesAsync();
    }
}
