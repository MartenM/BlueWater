using Bluewater.Core.Dto.Gallery;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Tests.TestSupport;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class PhotoTitleServiceTests : SqliteServiceTestBase
{
    private readonly IPhotoTitleService _sut;

    public PhotoTitleServiceTests()
    {
        _sut = GetService<IPhotoTitleService>();
        CurrentUserPermissions.Add(BluePermission.GalleryView);
        CurrentUserPermissions.Add(BluePermission.GalleryTag);
    }

    [Fact]
    public async Task ProposeAsync_CreatesTrimmedPendingTitle()
    {
        var photo = await CreatePhotoAsync();

        await _sut.ProposeAsync(photo.Id, new ProposePhotoTitleRequest("  Start van de race  "));

        var title = await Db.PhotoTitles.SingleAsync();
        title.PhotoId.ShouldBe(photo.Id);
        title.Text.ShouldBe("Start van de race");
        title.Status.ShouldBe(ModerationStatus.Pending);
    }

    [Fact]
    public async Task ProposeAsync_AllowsReproposal_AfterRejection()
    {
        var photo = await CreatePhotoAsync();
        await GalleryTestData.AddTitleAsync(Db, photo.Id, "Start", ModerationStatus.Rejected);

        await _sut.ProposeAsync(photo.Id, new ProposePhotoTitleRequest("Start"));

        (await Db.PhotoTitles.CountAsync(x => x.Status == ModerationStatus.Pending)).ShouldBe(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ProposeAsync_Throws_WhenTextEmpty(string text)
    {
        var photo = await CreatePhotoAsync();

        await Should.ThrowAsync<ValidationException>(() => _sut.ProposeAsync(photo.Id, new ProposePhotoTitleRequest(text)));
        (await Db.PhotoTitles.AnyAsync()).ShouldBeFalse();
    }

    [Fact]
    public async Task ProposeAsync_Throws_WhenTextTooLong()
    {
        var photo = await CreatePhotoAsync();

        await Should.ThrowAsync<ValidationException>(() =>
            _sut.ProposeAsync(photo.Id, new ProposePhotoTitleRequest(new string('a', 201))));
    }

    [Fact]
    public async Task ProposeAsync_Throws_WhenPhotoNotVisibleToCaller()
    {
        CurrentUserPermissions.Clear();
        var photo = await CreatePhotoAsync();

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.ProposeAsync(photo.Id, new ProposePhotoTitleRequest("Start")));
    }

    [Fact]
    public async Task ProposeAsync_Throws_WhenPhotoNotFound()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.ProposeAsync(Guid.NewGuid(), new ProposePhotoTitleRequest("Start")));
    }

    private async Task<Photo> CreatePhotoAsync()
    {
        var album = await GalleryTestData.CreateAlbumAsync(Db);
        return await GalleryTestData.CreatePhotoAsync(Db, album.Id);
    }
}
