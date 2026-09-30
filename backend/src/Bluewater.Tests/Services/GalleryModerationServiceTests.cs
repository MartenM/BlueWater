using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class GalleryModerationServiceTests : SqliteServiceTestBase
{
    private readonly IGalleryModerationService _sut;

    public GalleryModerationServiceTests()
    {
        _sut = GetService<IGalleryModerationService>();
    }

    [Fact]
    public async Task GetQueueAsync_GroupsPendingItemsBySubmitter()
    {
        var photo = await CreatePhotoAsync();
        var bob = await GalleryTestData.CreateMemberAsync(Db, "Bob", "Bakker");
        var anna = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");
        var tagged = await GalleryTestData.CreateMemberAsync(Db, "Tim", "Tagged");

        CurrentUserId = bob.Id;
        await GalleryTestData.AddTagAsync(Db, photo.Id, tagged.Id, ModerationStatus.Pending);
        await GalleryTestData.AddTitleAsync(Db, photo.Id, "Bob's titel", ModerationStatus.Pending);
        CurrentUserId = anna.Id;
        await GalleryTestData.AddTagAsync(Db, photo.Id, anna.Id, ModerationStatus.Pending);
        await GalleryTestData.AddTagAsync(Db, photo.Id, bob.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTitleAsync(Db, photo.Id, "Goedgekeurd", ModerationStatus.Approved);

        var queue = await _sut.GetQueueAsync();

        queue.Tags.Select(x => x.SubmitterName).ShouldBe(["Anna Vries", "Bob Bakker"]);
        queue.Tags[0].Items.ShouldHaveSingleItem().TaggedUserName.ShouldBe("Anna Vries");
        var bobsTag = queue.Tags[1].Items.ShouldHaveSingleItem();
        bobsTag.TaggedUserId.ShouldBe(tagged.Id);
        bobsTag.PhotoId.ShouldBe(photo.Id);
        bobsTag.ThumbnailVersion.ShouldBe(photo.ThumbnailFileId);
        bobsTag.AlbumTitle.ShouldBe("Album");

        var titleGroup = queue.Titles.ShouldHaveSingleItem();
        titleGroup.SubmitterId.ShouldBe(bob.Id);
        var title = titleGroup.Items.ShouldHaveSingleItem();
        title.Text.ShouldBe("Bob's titel");
        title.CurrentApprovedTitle.ShouldBe("Goedgekeurd");
    }

    [Fact]
    public async Task GetQueueAsync_ExcludesItemsOnDeletedPhotos()
    {
        var photo = await CreatePhotoAsync();
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Pending);
        await GalleryTestData.AddTitleAsync(Db, photo.Id, "Titel", ModerationStatus.Pending);
        Db.Photos.Remove(photo);
        await Db.SaveChangesAsync();

        var queue = await _sut.GetQueueAsync();

        queue.Tags.ShouldBeEmpty();
        queue.Titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReviewTagsAsync_ApprovesAndRejectsInBulk_StampingReviewer()
    {
        var photo = await CreatePhotoAsync();
        var a = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");
        var b = await GalleryTestData.CreateMemberAsync(Db, "Bob", "Bakker");
        var c = await GalleryTestData.CreateMemberAsync(Db, "Cor", "Claes");
        var tagA = await GalleryTestData.AddTagAsync(Db, photo.Id, a.Id, ModerationStatus.Pending);
        var tagB = await GalleryTestData.AddTagAsync(Db, photo.Id, b.Id, ModerationStatus.Pending);
        var tagC = await GalleryTestData.AddTagAsync(Db, photo.Id, c.Id, ModerationStatus.Pending);
        var moderator = Guid.NewGuid();
        CurrentServiceUserId = moderator;

        await _sut.ReviewTagsAsync(new ReviewRequest([tagA.Id, tagB.Id], true));
        await _sut.ReviewTagsAsync(new ReviewRequest([tagC.Id], false));

        var tags = await Db.PhotoTags.AsNoTracking().ToDictionaryAsync(x => x.Id);
        tags[tagA.Id].Status.ShouldBe(ModerationStatus.Approved);
        tags[tagB.Id].Status.ShouldBe(ModerationStatus.Approved);
        tags[tagC.Id].Status.ShouldBe(ModerationStatus.Rejected);
        tags.Values.ShouldAllBe(x => x.ReviewedByUserId == moderator && x.ReviewedAt != null);
    }

    [Fact]
    public async Task ReviewTagsAsync_RejectsApproval_WhenMemberAlreadyApprovedOnPhoto()
    {
        var photo = await CreatePhotoAsync();
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");
        // Two pending tags for the same member can only arise from concurrent proposals.
        var first = await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Pending);
        var second = await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Pending);

        await _sut.ReviewTagsAsync(new ReviewRequest([first.Id, second.Id], true));

        var statuses = await Db.PhotoTags.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Status);
        statuses[first.Id].ShouldBe(ModerationStatus.Approved);
        statuses[second.Id].ShouldBe(ModerationStatus.Rejected);
    }

    [Fact]
    public async Task ReviewTagsAsync_IgnoresNonPendingIds()
    {
        var photo = await CreatePhotoAsync();
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");
        var rejected = await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Rejected);

        await _sut.ReviewTagsAsync(new ReviewRequest([rejected.Id, Guid.NewGuid()], true));

        (await Db.PhotoTags.AsNoTracking().SingleAsync()).Status.ShouldBe(ModerationStatus.Rejected);
    }

    [Fact]
    public async Task ReviewTitlesAsync_Approving_SupersedesPreviouslyApprovedTitle()
    {
        var photo = await CreatePhotoAsync();
        var old = await GalleryTestData.AddTitleAsync(Db, photo.Id, "Oud", ModerationStatus.Approved);
        var proposal = await GalleryTestData.AddTitleAsync(Db, photo.Id, "Nieuw", ModerationStatus.Pending);

        await _sut.ReviewTitlesAsync(new ReviewRequest([proposal.Id], true));

        var statuses = await Db.PhotoTitles.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Status);
        statuses[old.Id].ShouldBe(ModerationStatus.Rejected);
        statuses[proposal.Id].ShouldBe(ModerationStatus.Approved);
    }

    [Fact]
    public async Task ReviewTitlesAsync_BulkApproveOfSamePhoto_LeavesExactlyOneApproved_LastWins()
    {
        var photo = await CreatePhotoAsync();
        var first = await GalleryTestData.AddTitleAsync(Db, photo.Id, "Eerste", ModerationStatus.Pending);
        var second = await GalleryTestData.AddTitleAsync(Db, photo.Id, "Tweede", ModerationStatus.Pending);

        await _sut.ReviewTitlesAsync(new ReviewRequest([first.Id, second.Id], true));

        var approved = await Db.PhotoTitles.Where(x => x.Status == ModerationStatus.Approved).ToListAsync();
        approved.ShouldHaveSingleItem().Id.ShouldBe(second.Id);
    }

    [Fact]
    public async Task ReviewTitlesAsync_Rejecting_KeepsCurrentApprovedTitle()
    {
        var photo = await CreatePhotoAsync();
        var current = await GalleryTestData.AddTitleAsync(Db, photo.Id, "Huidig", ModerationStatus.Approved);
        var proposal = await GalleryTestData.AddTitleAsync(Db, photo.Id, "Voorstel", ModerationStatus.Pending);

        await _sut.ReviewTitlesAsync(new ReviewRequest([proposal.Id], false));

        var statuses = await Db.PhotoTitles.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Status);
        statuses[current.Id].ShouldBe(ModerationStatus.Approved);
        statuses[proposal.Id].ShouldBe(ModerationStatus.Rejected);
    }

    [Fact]
    public async Task PhotoDetail_ShowsOnlyApprovedTagsAndTitle_ToGalleryViewers()
    {
        var photo = await CreatePhotoAsync();
        var approved = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");
        var pending = await GalleryTestData.CreateMemberAsync(Db, "Bob", "Bakker");
        await GalleryTestData.AddTagAsync(Db, photo.Id, approved.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTagAsync(Db, photo.Id, pending.Id, ModerationStatus.Pending);
        await GalleryTestData.AddTitleAsync(Db, photo.Id, "Goedgekeurd", ModerationStatus.Approved);
        await GalleryTestData.AddTitleAsync(Db, photo.Id, "Voorstel", ModerationStatus.Pending);
        CurrentUserPermissions.Add(BluePermission.GalleryView);
        CurrentServiceUserId = pending.Id;

        var detail = await GetService<IGalleryPhotoService>().GetDetailAsync(photo.Id);

        detail.ApprovedTitle.ShouldBe("Goedgekeurd");
        detail.Tags.ShouldHaveSingleItem().UserId.ShouldBe(approved.Id);
        detail.MyTagStatus.ShouldBe(ModerationStatus.Pending);

        var album = await GetService<IGalleryAlbumService>().GetAsync(photo.AlbumId);
        album.Photos.ShouldHaveSingleItem().ApprovedTitle.ShouldBe("Goedgekeurd");
    }

    [Fact]
    public async Task PhotoDetail_HidesNamesAndTitles_FromAnonymousVisitorsOfPublicAlbum()
    {
        var album = await GalleryTestData.CreateAlbumAsync(Db, isPublished: true, isPublic: true);
        var photo = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Approved);
        await GalleryTestData.AddTitleAsync(Db, photo.Id, "Goedgekeurd", ModerationStatus.Approved);

        var detail = await GetService<IGalleryPhotoService>().GetDetailAsync(photo.Id);

        detail.ApprovedTitle.ShouldBeNull();
        detail.Tags.ShouldBeEmpty();
        detail.MyTagStatus.ShouldBeNull();

        var albumDto = await GetService<IGalleryAlbumService>().GetAsync(album.Id);
        albumDto.Photos.ShouldHaveSingleItem().ApprovedTitle.ShouldBeNull();
    }

    private async Task<Photo> CreatePhotoAsync()
    {
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        return await GalleryTestData.CreatePhotoAsync(Db, album.Id);
    }
}
