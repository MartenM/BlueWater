using Bluewater.Domain.Models.Files;
using Bluewater.Core.Dto.Content;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Services.Content;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Services.Abstractions;
using Bluewater.Tests.TestSupport;
using ImageMagick;
using static Bluewater.Tests.TestSupport.ContentTestData;

namespace Bluewater.Tests.Services;

public class PageAssetServiceTests : SqliteServiceTestBase
{
    private readonly IPageAssetService _sut;

    public PageAssetServiceTests()
    {
        _sut = GetService<IPageAssetService>();
    }

    [Fact]
    public async Task UploadAsync_Image_IsProcessedInBackground_WithoutWatermark()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        await LogInAsync(BluePermission.PagesManage);

        var dto = await _sut.UploadAsync(page.Id, new MemoryStream(TestImages.Jpeg(1200, 800)), "../foto.JPG");

        dto.Kind.ShouldBe(PageAssetKind.Image);
        dto.FileName.ShouldBe("foto.JPG");
        dto.ContentType.ShouldBe("image/jpeg");
        dto.Status.ShouldBe(PageAssetStatus.Processing);
        BackgroundJobClient.EnqueuedJobs.ShouldHaveSingleItem().Type.ShouldBe(typeof(PageAssetProcessingJob));

        await GetService<PageAssetProcessingJob>().ExecuteAsync(dto.Id);

        var (_, metadata, content) = await _sut.GetContentAsync(dto.Id, PageAssetVariant.Display);
        await content.DisposeAsync();
        metadata.ContentType.ShouldBe("image/jpeg");
        (await _sut.ListAsync(page.Id)).Single().Status.ShouldBe(PageAssetStatus.Ready);
    }

    [Fact]
    public async Task UploadAsync_Document_IsReadyImmediately()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        await LogInAsync(BluePermission.PagesManage);

        var dto = await _sut.UploadAsync(page.Id, new MemoryStream("%PDF-1.4"u8.ToArray()), "reglement.pdf");

        dto.Kind.ShouldBe(PageAssetKind.Document);
        dto.ContentType.ShouldBe("application/pdf");
        dto.Status.ShouldBe(PageAssetStatus.Ready);
        BackgroundJobClient.EnqueuedJobs.ShouldBeEmpty();
    }

    [Fact]
    public async Task UploadAsync_RejectsUnsupportedFiles_AndNonEditors()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        await LogInAsync();

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.UploadAsync(page.Id, new MemoryStream([1]), "a.pdf"));

        CurrentUserPermissions.Add(BluePermission.PagesManage);
        await Should.ThrowAsync<BlueValidationException>(() => _sut.UploadAsync(page.Id, new MemoryStream([1]), "virus.exe"));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.UploadAsync(page.Id, new MemoryStream([1, 2, 3]), "nep.png"));
    }

    [Fact]
    public async Task GetContentAsync_PublishedAssetOnPublicPage_IsServedAnonymously()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        var asset = await AddStoredAssetAsync(page.Id, PageAssetKind.Document);
        await AddRevisionAsync(Db, page.Id, DocOf(FileBlock(asset.Id)));

        var (served, _, content) = await _sut.GetContentAsync(asset.Id, PageAssetVariant.Original);
        await content.DisposeAsync();

        served.Id.ShouldBe(asset.Id);
    }

    [Fact]
    public async Task GetContentAsync_AssetOnMembersOnlyPage_RequiresViewAccess()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Leden", visibility: ContentVisibility.Members);
        var asset = await AddStoredAssetAsync(page.Id, PageAssetKind.Image);
        await AddRevisionAsync(Db, page.Id, DocOf(ImageBlock(asset.Id)));

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetContentAsync(asset.Id, PageAssetVariant.Display));

        await LogInAsync();
        var (_, _, content) = await _sut.GetContentAsync(asset.Id, PageAssetVariant.Display);
        await content.DisposeAsync();
    }

    [Fact]
    public async Task GetContentAsync_DiscountBanner_IsServedToMembers_UntilRemovedFromTheList()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Kortingen", visibility: ContentVisibility.Members);
        var banner = await AddStoredAssetAsync(page.Id, PageAssetKind.Image);
        await AddRevisionAsync(Db, page.Id, DocOf(DiscountListBlock(banner.Id)));

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetContentAsync(banner.Id, PageAssetVariant.Display));

        await LogInAsync();
        var (_, _, content) = await _sut.GetContentAsync(banner.Id, PageAssetVariant.Display);
        await content.DisposeAsync();

        await AddRevisionAsync(Db, page.Id, DocOf(DiscountListBlock()));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetContentAsync(banner.Id, PageAssetVariant.Display));
    }

    [Fact]
    public async Task GetContentAsync_DraftOnlyAsset_IsServedToEditorsOnly()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        var asset = await AddStoredAssetAsync(page.Id, PageAssetKind.Image);
        await AddRevisionAsync(Db, page.Id, Doc("zonder afbeelding"));

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetContentAsync(asset.Id, PageAssetVariant.Display));

        await LogInAsync(BluePermission.PagesManage);
        var (_, _, content) = await _sut.GetContentAsync(asset.Id, PageAssetVariant.Display);
        await content.DisposeAsync();
    }

    [Fact]
    public async Task GetContentAsync_IsNotFound_AfterPageIsArchived()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina", slug: "pagina");
        var asset = await AddStoredAssetAsync(page.Id, PageAssetKind.Document);
        await AddRevisionAsync(Db, page.Id, DocOf(FileBlock(asset.Id)));

        await LogInAsync(BluePermission.PagesManage);
        await GetService<IPageTreeService>().ArchiveAsync(page.Id);

        // Not even editors: the asset is archived along with its page.
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetContentAsync(asset.Id, PageAssetVariant.Original));
    }

    private async Task<PageAsset> AddStoredAssetAsync(Guid nodeId, PageAssetKind kind)
    {
        var bytes = kind == PageAssetKind.Image ? TestImages.Png(10, 10, MagickColors.Red) : "%PDF"u8.ToArray();
        var file = await GetService<IFileStorageService>().StoreAsync(FileCategory.PhotosFull, new MemoryStream(bytes), "f", "application/octet-stream");
        return await AddAssetAsync(Db, nodeId, kind, file.Id);
    }

    private async Task LogInAsync(params BluePermission[] permissions)
    {
        var user = await CreateUserAsync($"user-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.com");
        CurrentServiceUserId = user.Id;
        foreach (var p in permissions) CurrentUserPermissions.Add(p);
    }
}
