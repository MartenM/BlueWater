using Bluewater.Domain.Models.Files;
using System.Text.Json.Nodes;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Content;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Services.Abstractions;
using Bluewater.Tests.TestSupport;
using static Bluewater.Tests.TestSupport.ContentTestData;

namespace Bluewater.Tests.Services;

public class PageContentValidatorTests : SqliteServiceTestBase
{
    private readonly PageContentValidator _sut;

    public PageContentValidatorTests()
    {
        _sut = GetService<PageContentValidator>();
    }

    [Fact]
    public async Task ValidateAsync_AcceptsKnownNodes_AndDropsUnknownAttributes()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        var json = DocOf(
            """{"type":"heading","attrs":{"level":2,"textAlign":"left"},"content":[{"type":"text","text":"Kop"}]}""",
            """{"type":"paragraph","content":[{"type":"text","text":"link","marks":[{"type":"bold"},{"type":"link","attrs":{"href":"https://example.org","target":"_blank","rel":"noopener"}}]},{"type":"hardBreak"}]}""",
            """{"type":"bulletList","content":[{"type":"listItem","content":[{"type":"paragraph","content":[{"type":"text","text":"a"}]}]}]}""",
            """{"type":"blockquote","content":[{"type":"paragraph"}]}""",
            """{"type":"horizontalRule"}""",
            """{"type":"youtube","attrs":{"videoId":"dQw4w9WgXcQ","width":640}}""");

        var result = JsonNode.Parse(await _sut.ValidateAsync(page.Id, json))!.AsObject();

        var blocks = result["content"]!.AsArray();
        blocks.Count.ShouldBe(6);
        blocks[0]!["attrs"]!.AsObject().Select(p => p.Key).ShouldBe(["level"]);
        var link = blocks[1]!["content"]![0]!["marks"]![1]!;
        link["attrs"]!.AsObject().Select(p => p.Key).ShouldBe(["href"]);
        blocks[5]!["attrs"]!.AsObject().Select(p => p.Key).ShouldBe(["videoId"]);
    }

    [Theory]
    [InlineData("""{"type":"table","content":[]}""")]
    [InlineData("""{"type":"heading","attrs":{"level":1},"content":[{"type":"text","text":"H1"}]}""")]
    [InlineData("""{"type":"paragraph","content":[{"type":"text","text":"x","marks":[{"type":"link","attrs":{"href":"javascript:alert(1)"}}]}]}""")]
    [InlineData("""{"type":"paragraph","content":[{"type":"text","text":"x","marks":[{"type":"link","attrs":{"href":"//evil.example"}}]}]}""")]
    [InlineData("""{"type":"paragraph","content":[{"type":"text","text":"x","marks":[{"type":"underline"}]}]}""")]
    [InlineData("""{"type":"youtube","attrs":{"videoId":"https://youtu.be/dQw4w9WgXcQ"}}""")]
    [InlineData("""{"type":"component","attrs":{"name":"doesNotExist","settings":{}}}""")]
    [InlineData("""{"type":"paragraph","content":[{"type":"paragraph"}]}""")]
    public async Task ValidateAsync_RejectsDisallowedContent(string block)
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");

        await Should.ThrowAsync<BlueValidationException>(() => _sut.ValidateAsync(page.Id, DocOf(block)));
    }

    [Fact]
    public async Task ValidateAsync_RejectsNonDocumentAndOversizedJson()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");

        await Should.ThrowAsync<BlueValidationException>(() => _sut.ValidateAsync(page.Id, """{"type":"paragraph"}"""));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.ValidateAsync(page.Id, "not json"));
        await Should.ThrowAsync<BlueValidationException>(() =>
            _sut.ValidateAsync(page.Id, Doc(new string('a', PageContentValidator.MaxJsonLength))));
    }

    [Fact]
    public async Task ValidateAsync_AcceptsOwnAssets_RejectsOtherPagesAssetsAndWrongKind()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        var other = await AddNodeAsync(Db, ContentNodeType.Page, "Ander");
        var image = await AddAssetAsync(Db, page.Id, PageAssetKind.Image, await StoreFileAsync());
        var document = await AddAssetAsync(Db, page.Id, PageAssetKind.Document, await StoreFileAsync());
        var foreign = await AddAssetAsync(Db, other.Id, PageAssetKind.Image, await StoreFileAsync());

        await _sut.ValidateAsync(page.Id, DocOf(ImageBlock(image.Id), FileBlock(document.Id)));

        await Should.ThrowAsync<BlueValidationException>(() => _sut.ValidateAsync(page.Id, DocOf(ImageBlock(foreign.Id))));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.ValidateAsync(page.Id, DocOf(ImageBlock(Guid.NewGuid()))));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.ValidateAsync(page.Id, DocOf(ImageBlock(document.Id))));
    }

    [Fact]
    public async Task ValidateAsync_NormalizesMemberListSettings_AndRejectsUnknownGroup()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        var category = new UserGroupCategory { Id = Guid.NewGuid(), Name = "Leden", Description = "" };
        var group = new UserGroup { Id = Guid.NewGuid(), Name = "Bestuur", Description = "", UserGroupCategoryId = category.Id };
        Db.UserGroupCategories.Add(category);
        Db.UserGroups.Add(group);
        await Db.SaveChangesAsync();

        var block = """{"type":"component","attrs":{"name":"memberList","settings":{"groupId":"GROUP","email":true}}}"""
            .Replace("GROUP", group.Id.ToString());
        var result = JsonNode.Parse(await _sut.ValidateAsync(page.Id, DocOf(block)))!;

        var settings = result["content"]![0]!["attrs"]!["settings"]!.AsObject();
        settings.Select(p => p.Key).ShouldBe(["groupId", "roleId", "showPhoto", "showRole"]);
        settings["showPhoto"]!.GetValue<bool>().ShouldBeTrue();

        await Should.ThrowAsync<BlueValidationException>(() => _sut.ValidateAsync(page.Id, DocOf(MemberListBlock(Guid.NewGuid()))));
    }

    [Fact]
    public async Task ValidateAsync_NormalizesDiscountList()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        var banner = await AddAssetAsync(Db, page.Id, PageAssetKind.Image, await StoreFileAsync());
        var block = """{"type":"discountList","attrs":{"extra":1,"items":[{"title":" Korting ","description":"Regel 1\nRegel 2 ","assetId":"ASSET","extra":true}]}}"""
            .Replace("ASSET", banner.Id.ToString());

        var result = JsonNode.Parse(await _sut.ValidateAsync(page.Id, DocOf(block, DiscountListBlock())))!;

        var attrs = result["content"]![0]!["attrs"]!.AsObject();
        attrs.Select(p => p.Key).ShouldBe(["items"]);
        var item = attrs["items"]!.AsArray().ShouldHaveSingleItem()!.AsObject();
        item.Select(p => p.Key).ShouldBe(["title", "description", "assetId"]);
        item["title"]!.GetValue<string>().ShouldBe("Korting");
        item["description"]!.GetValue<string>().ShouldBe("Regel 1\nRegel 2");
        result["content"]![1]!["attrs"]!["items"]!.AsArray().ShouldBeEmpty();
    }

    [Fact]
    public async Task ValidateAsync_RejectsInvalidDiscounts()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        var other = await AddNodeAsync(Db, ContentNodeType.Page, "Ander");
        var banner = await AddAssetAsync(Db, page.Id, PageAssetKind.Image, await StoreFileAsync());
        var document = await AddAssetAsync(Db, page.Id, PageAssetKind.Document, await StoreFileAsync());
        var foreign = await AddAssetAsync(Db, other.Id, PageAssetKind.Image, await StoreFileAsync());

        var valid = DiscountListBlock(banner.Id);
        await _sut.ValidateAsync(page.Id, DocOf(valid));

        string[] invalid =
        [
            """{"type":"discountList"}""",
            """{"type":"discountList","attrs":{"items":{}}}""",
            """{"type":"discountList","attrs":{"items":["x"]}}""",
            valid.Replace("Korting", " "),
            valid.Replace("Korting", new string('a', 201)),
            valid.Replace("Uitleg", " "),
            valid.Replace("Uitleg", new string('a', 2001)),
            valid.Replace(banner.Id.ToString(), ""),
            DiscountListBlock(foreign.Id),
            DiscountListBlock(document.Id),
            DiscountListBlock(Enumerable.Repeat(banner.Id, PageContentValidator.MaxDiscounts + 1).ToArray()),
        ];
        foreach (var block in invalid)
            await Should.ThrowAsync<BlueValidationException>(() => _sut.ValidateAsync(page.Id, DocOf(block)), block);
    }

    private async Task<Guid> StoreFileAsync() =>
        (await GetService<IFileStorageService>().StoreAsync(FileCategory.PhotosFull, new MemoryStream([1]), "f", "application/octet-stream")).Id;

    [Theory]
    [InlineData("https://example.org", true)]
    [InlineData("mailto:info@example.org", true)]
    [InlineData("/agenda", true)]
    [InlineData("//evil.example", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("data:text/html,x", false)]
    [InlineData("", false)]
    public void IsSafeHref(string href, bool expected)
    {
        PageContentValidator.IsSafeHref(href).ShouldBe(expected);
    }
}
