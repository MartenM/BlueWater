using System.Text.Json.Nodes;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Services.Content;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Context;
using Bluewater.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class ContentSeederTests : SqliteServiceTestBase
{
    private readonly ContentSeeder _sut;

    public ContentSeederTests()
    {
        _sut = GetService<ContentSeeder>();
    }

    [Fact]
    public async Task SeedAsync_SeedsMenuAndPublishedPages()
    {
        await _sut.SeedAsync();

        var roots = await Db.ContentNodes.Where(n => n.ParentId == null).OrderBy(n => n.SortOrder).Select(n => n.MenuLabel).ToListAsync();
        roots.ShouldBe(["Actueel", "Over", "Lidmaatschap", "Tools", "Contact"]);

        var pages = await Db.ContentNodes.Where(n => n.Type == ContentNodeType.Page).Include(n => n.Revisions).ToListAsync();
        pages.Count.ShouldBe(7);
        foreach (var page in pages)
        {
            page.Revisions.Single().Number.ShouldBe(1);
            JsonNode.Parse(page.Revisions.Single().ContentJson)!["type"]!.GetValue<string>().ShouldBe("doc");
        }
    }

    [Fact]
    public async Task SeedAsync_IsIdempotent_AndDoesNotReseedAnArchivedTree()
    {
        await _sut.SeedAsync();
        var count = await Db.ContentNodes.CountAsync();

        await _sut.SeedAsync();
        (await Db.ContentNodes.CountAsync()).ShouldBe(count);

        var tree = GetService<IPageTreeService>();
        foreach (var root in await tree.GetTreeAsync())
            await tree.ArchiveAsync(root.Id);

        await _sut.SeedAsync();
        (await Db.ContentNodes.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SeedAsync_UsesOnlyKnownBuiltInRouteKeys()
    {
        await _sut.SeedAsync();

        var keys = await Db.ContentNodes.Where(n => n.Type == ContentNodeType.BuiltIn).Select(n => n.BuiltInRouteKey).ToListAsync();
        keys.ShouldNotBeEmpty();
        keys.ShouldAllBe(k => BuiltInRouteRegistry.Find(k) != null);
    }

    [Fact]
    public async Task SeedAsync_GroupsToolsIntoColumns_WithIcons()
    {
        await _sut.SeedAsync();

        var tools = await Db.ContentNodes.SingleAsync(n => n.ParentId == null && n.MenuLabel == "Tools");
        var columns = await Db.ContentNodes.Where(n => n.ParentId == tools.Id).OrderBy(n => n.SortOrder).ToListAsync();
        columns.Select(c => c.MenuLabel).ShouldBe(["Planning", "Leden & Groepen", "Website"]);
        columns.ShouldAllBe(c => c.Type == ContentNodeType.Group && c.Icon != null);

        var columnIds = columns.Select(c => c.Id).ToList();
        var entries = await Db.ContentNodes.Where(n => n.ParentId != null && columnIds.Contains(n.ParentId.Value)).ToListAsync();
        entries.ShouldAllBe(e => e.Type == ContentNodeType.BuiltIn && e.Icon != null);
        // Every registered tools.* route is placed in exactly one column.
        entries.Select(e => e.BuiltInRouteKey).OrderBy(k => k).ShouldBe(
            BuiltInRouteRegistry.All.Where(r => r.Key.StartsWith("tools.")).Select(r => r.Key).OrderBy(k => k));
    }

    [Fact]
    public async Task SeededMenu_HidesToolsFromAnonymous_AndShowsThemToAPermittedUser()
    {
        await _sut.SeedAsync();
        var nav = GetService<INavigationService>();

        var anonymous = await nav.GetMenuAsync();
        anonymous.Select(i => i.Label).ShouldBe(["Actueel", "Over", "Lidmaatschap", "Contact"]);
        anonymous[0].Children.Select(c => c.Label).ShouldBe(["Home", "Nieuws", "Agenda", "Foto's"]);
        anonymous[1].Children.Select(c => c.Href).ShouldBe(["/page/over/de-club", "/page/over/bestuur", "/page/over/geschiedenis"]);

        CurrentServiceUserId = (await CreateUserAsync()).Id;
        CurrentUserPermissions.Add(BluePermission.PagesManage);
        var manager = await nav.GetMenuAsync();
        var website = manager.Single(i => i.Label == "Tools").Children.Single();
        website.Label.ShouldBe("Website");
        website.Children.Single().Href.ShouldBe("/tools/pages");
    }

    [Fact]
    public async Task SeedAsync_AddsMemberListToBestuurPage_WhenABoardRoleExists()
    {
        await CreateCurrentSeasonAsync();
        var category = new UserGroupCategory { Id = Guid.NewGuid(), Name = "Algemeen", Description = "" };
        var role = new UserGroupCategoryRole
        {
            Id = Guid.NewGuid(), UserGroupCategoryId = category.Id, SortOrder = 1,
            NamePlural = "Bestuursleden", NameMasculine = "Bestuurslid", NameFeminine = "Bestuurslid",
        };
        var group = new UserGroup { Id = Guid.NewGuid(), Name = "Leden", Description = "", UserGroupCategoryId = category.Id };
        Db.UserGroupCategories.Add(category);
        Db.UserGroupCategoryRoles.Add(role);
        Db.UserGroups.Add(group);
        await Db.SaveChangesAsync();

        await _sut.SeedAsync();

        var bestuur = await Db.ContentNodes.Include(n => n.Revisions).SingleAsync(n => n.Slug == "bestuur");
        var component = JsonNode.Parse(bestuur.Revisions.Single().ContentJson)!["content"]!.AsArray()
            .Single(n => n!["type"]!.GetValue<string>() == "component")!;
        component["attrs"]!["name"]!.GetValue<string>().ShouldBe("memberList");
        component["attrs"]!["settings"]!["groupId"]!.GetValue<string>().ShouldBe(group.Id.ToString());
        component["attrs"]!["settings"]!["roleId"]!.GetValue<string>().ShouldBe(role.Id.ToString());
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 3)]
    public async Task SeedAsync_AddsMembersOnlyDiscountPage_WithExamplesOnlyWhenAsked(bool includeExamples, int expected)
    {
        await _sut.SeedAsync(includeExamples);

        var page = await Db.ContentNodes.Include(n => n.Revisions).SingleAsync(n => n.Slug == "kortingen");
        page.Visibility.ShouldBe(ContentVisibility.Members);

        var json = page.Revisions.Single().ContentJson;
        var list = JsonNode.Parse(json)!["content"]!.AsArray().Single(n => n!["type"]!.GetValue<string>() == "discountList")!;
        list["attrs"]!["items"]!.AsArray().Count.ShouldBe(expected);

        var assets = await Db.PageAssets.Where(a => a.ContentNodeId == page.Id).ToListAsync();
        assets.Count.ShouldBe(expected);
        assets.ShouldAllBe(a => a.Status == PageAssetStatus.Ready && a.DisplayFileId != null && a.ThumbnailFileId != null);

        // Also proves every banner id belongs to this page.
        await GetService<PageContentValidator>().ValidateAsync(page.Id, json);
    }

    [Fact]
    public async Task SeedAsync_UsesTextOnlyBestuurPage_WhenNoBoardGroupOrRoleExists()
    {
        await _sut.SeedAsync();

        var bestuur = await Db.ContentNodes.Include(n => n.Revisions).SingleAsync(n => n.Slug == "bestuur");
        bestuur.Revisions.Single().ContentJson.ShouldNotContain("\"component\"");
    }
}
