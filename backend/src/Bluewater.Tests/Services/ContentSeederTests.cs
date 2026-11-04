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
        pages.Count.ShouldBe(6);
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
        manager.Single(i => i.Label == "Tools").Children.Single().Href.ShouldBe("/tools/pages");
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

    [Fact]
    public async Task SeedAsync_UsesTextOnlyBestuurPage_WhenNoBoardGroupOrRoleExists()
    {
        await _sut.SeedAsync();

        var bestuur = await Db.ContentNodes.Include(n => n.Revisions).SingleAsync(n => n.Slug == "bestuur");
        bestuur.Revisions.Single().ContentJson.ShouldNotContain("\"component\"");
    }
}
