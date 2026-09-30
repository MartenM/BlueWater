using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class PhotoTagServiceTests : SqliteServiceTestBase
{
    private readonly IPhotoTagService _sut;

    public PhotoTagServiceTests()
    {
        _sut = GetService<IPhotoTagService>();
        CurrentUserPermissions.Add(BluePermission.GalleryView);
        CurrentUserPermissions.Add(BluePermission.GalleryTag);
    }

    [Fact]
    public async Task TagAsync_CreatesPendingTag_StampedWithSubmitter()
    {
        var (photo, member) = await CreatePhotoAndMemberAsync();
        var submitter = await GalleryTestData.CreateMemberAsync(Db, "Sam", "Submitter");
        CurrentUserId = submitter.Id;

        await _sut.TagAsync(photo.Id, new TagPhotoRequest(member.Id));

        var tag = await Db.PhotoTags.SingleAsync();
        tag.PhotoId.ShouldBe(photo.Id);
        tag.UserId.ShouldBe(member.Id);
        tag.Status.ShouldBe(ModerationStatus.Pending);
        tag.CreatedByUserId.ShouldBe(submitter.Id);
    }

    [Fact]
    public async Task TagAsync_Throws_WhenPendingTagExists()
    {
        var (photo, member) = await CreatePhotoAndMemberAsync();
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Pending);

        var ex = await Should.ThrowAsync<BlueValidationException>(() => _sut.TagAsync(photo.Id, new TagPhotoRequest(member.Id)));

        ex.Message.ShouldContain("Anna de Vries");
        ex.Message.ShouldContain("wacht op goedkeuring");
        (await Db.PhotoTags.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task TagAsync_Throws_WhenApprovedTagExists()
    {
        var (photo, member) = await CreatePhotoAndMemberAsync();
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Approved);

        var ex = await Should.ThrowAsync<BlueValidationException>(() => _sut.TagAsync(photo.Id, new TagPhotoRequest(member.Id)));

        ex.Message.ShouldContain("staat al op deze foto");
    }

    [Fact]
    public async Task TagAsync_AllowsRetag_AfterRejection()
    {
        var (photo, member) = await CreatePhotoAndMemberAsync();
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Rejected);

        await _sut.TagAsync(photo.Id, new TagPhotoRequest(member.Id));

        var statuses = await Db.PhotoTags.Select(x => x.Status).ToListAsync();
        statuses.ShouldBe([ModerationStatus.Rejected, ModerationStatus.Pending], ignoreOrder: true);
    }

    [Fact]
    public async Task TagAsync_AllowsRetag_AfterRemoval()
    {
        var (photo, member) = await CreatePhotoAndMemberAsync();
        var tag = await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Approved);
        Db.PhotoTags.Remove(tag);
        await Db.SaveChangesAsync();

        await _sut.TagAsync(photo.Id, new TagPhotoRequest(member.Id));

        (await Db.PhotoTags.SingleAsync()).Status.ShouldBe(ModerationStatus.Pending);
    }

    [Fact]
    public async Task TagAsync_Throws_WhenPhotoNotVisibleToCaller()
    {
        var draft = await GalleryTestData.CreateAlbumAsync(Db, isPublished: false);
        var photo = await GalleryTestData.CreatePhotoAsync(Db, draft.Id);
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.TagAsync(photo.Id, new TagPhotoRequest(member.Id)));
    }

    [Fact]
    public async Task TagAsync_Throws_WhenPhotoStillProcessing()
    {
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        var photo = await GalleryTestData.CreatePhotoAsync(Db, album.Id, PhotoStatus.Processing);
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.TagAsync(photo.Id, new TagPhotoRequest(member.Id)));
    }

    [Fact]
    public async Task TagAsync_Throws_WhenUserNotFound()
    {
        var (photo, _) = await CreatePhotoAndMemberAsync();

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.TagAsync(photo.Id, new TagPhotoRequest(Guid.NewGuid())));
    }

    [Fact]
    public async Task RemoveOwnTagAsync_SoftDeletesCallersTag()
    {
        var (photo, member) = await CreatePhotoAndMemberAsync();
        var tag = await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Approved);
        CurrentServiceUserId = member.Id;
        CurrentUserId = member.Id;

        await _sut.RemoveOwnTagAsync(photo.Id);

        (await Db.PhotoTags.AnyAsync()).ShouldBeFalse();
        var deleted = await Db.PhotoTags.IgnoreQueryFilters().SingleAsync(x => x.Id == tag.Id);
        deleted.DeletedAt.ShouldNotBeNull();
        deleted.DeletedByUserId.ShouldBe(member.Id);
    }

    [Fact]
    public async Task RemoveOwnTagAsync_Throws_WhenCallerNotTagged()
    {
        var (photo, member) = await CreatePhotoAndMemberAsync();
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Approved);
        CurrentServiceUserId = Guid.NewGuid();

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.RemoveOwnTagAsync(photo.Id));
        (await Db.PhotoTags.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task RemoveTagAsync_SoftDeletesAnyMembersTag()
    {
        var (photo, member) = await CreatePhotoAndMemberAsync();
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Pending);

        await _sut.RemoveTagAsync(photo.Id, member.Id);

        (await Db.PhotoTags.AnyAsync()).ShouldBeFalse();
        (await Db.PhotoTags.IgnoreQueryFilters().CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task RemoveTagAsync_IgnoresRejectedTags()
    {
        var (photo, member) = await CreatePhotoAndMemberAsync();
        await GalleryTestData.AddTagAsync(Db, photo.Id, member.Id, ModerationStatus.Rejected);

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.RemoveTagAsync(photo.Id, member.Id));
    }

    [Fact]
    public async Task SearchMembersAsync_ReturnsActiveMembers()
    {
        var season = await CreateCurrentSeasonAsync();
        var member = await GalleryTestData.CreateMemberAsync(Db, "Jan", "Bakker");
        await GalleryTestData.CreateMemberAsync(Db, "Piet", "Inactief");
        var category = new UserGroupCategory { Id = Guid.NewGuid(), Name = "Cat" };
        var group = new UserGroup { Id = Guid.NewGuid(), Name = "Group", UserGroupCategoryId = category.Id };
        var instance = new UserGroupInstance { Id = Guid.NewGuid(), UserGroupId = group.Id, SeasonId = season.Id };
        Db.UserGroupCategories.Add(category);
        Db.UserGroups.Add(group);
        Db.UserGroupInstances.Add(instance);
        Db.UserGroupInstanceMembers.Add(new UserGroupInstanceMember { UserGroupInstanceId = instance.Id, UserId = member.Id });
        await Db.SaveChangesAsync();

        var result = await _sut.SearchMembersAsync("jan");

        result.ShouldHaveSingleItem().Id.ShouldBe(member.Id);
    }

    private async Task<(Photo Photo, BlueUser Member)> CreatePhotoAndMemberAsync()
    {
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        var photo = await GalleryTestData.CreatePhotoAsync(Db, album.Id);
        var member = await GalleryTestData.CreateMemberAsync(Db, "Anna", "Vries");
        member.SurnamePrefix = "de";
        await Db.SaveChangesAsync();
        return (photo, member);
    }
}
