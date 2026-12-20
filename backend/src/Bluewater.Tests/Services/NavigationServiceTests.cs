using Bluewater.Core.Dto.Content;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Services.Content;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Groups;
using Bluewater.Tests.TestSupport;

namespace Bluewater.Tests.Services;

/// <summary>Covers NavigationService plus the view/edit rules of ContentAccessService it relies on.</summary>
public class NavigationServiceTests : SqliteServiceTestBase
{
    private readonly INavigationService _sut;
    private readonly IContentAccessService _access;

    public NavigationServiceTests()
    {
        _sut = GetService<INavigationService>();
        _access = GetService<IContentAccessService>();
    }

    [Fact]
    public async Task GetMenuAsync_ReturnsEmpty_WhenTreeIsEmpty()
    {
        (await _sut.GetMenuAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task GetMenuAsync_BuildsHrefsForEachNodeType_InSortOrder()
    {
        var over = await AddAsync(ContentNodeType.Group, "Over", slug: "over", sortOrder: 1);
        await AddAsync(ContentNodeType.Page, "Bestuur", over, slug: "bestuur", sortOrder: 1);
        await AddAsync(ContentNodeType.Page, "De Club", over, slug: "de-club", sortOrder: 0);
        await AddAsync(ContentNodeType.BuiltIn, "Nieuws", builtInRouteKey: "news", sortOrder: 0);
        await AddAsync(ContentNodeType.External, "Bond", externalUrl: "https://example.org", sortOrder: 2);

        var menu = await _sut.GetMenuAsync();

        menu.Select(i => i.Label).ShouldBe(["Nieuws", "Over", "Bond"]);
        menu[0].Href.ShouldBe("/news");
        menu[0].External.ShouldBeFalse();
        menu[1].Href.ShouldBeNull();
        menu[1].Children.Select(c => (c.Label, c.Href)).ShouldBe([("De Club", "/page/over/de-club"), ("Bestuur", "/page/over/bestuur")]);
        menu[2].Href.ShouldBe("https://example.org");
        menu[2].External.ShouldBeTrue();
    }

    [Fact]
    public async Task GetMenuAsync_HidesPublicChildOfMembersOnlyParent_ForAnonymous()
    {
        var members = await AddAsync(ContentNodeType.Page, "Leden", visibility: ContentVisibility.Members);
        // Stored as Public, but the members-only ancestor still narrows it.
        var child = await AddAsync(ContentNodeType.Page, "Kind", members, visibility: ContentVisibility.Public);
        await AddAsync(ContentNodeType.Page, "Openbaar");

        (await _sut.GetMenuAsync()).Select(i => i.Label).ShouldBe(["Openbaar"]);
        (await _access.GetContextAsync()).CanView(child.Id).ShouldBeFalse();

        await LogInAsync();
        var menu = await _sut.GetMenuAsync();
        menu.Select(i => i.Label).ShouldBe(["Leden", "Openbaar"]);
        menu[0].Children.Single().Label.ShouldBe("Kind");
    }

    [Fact]
    public async Task GetMenuAsync_ShowsRestrictedNode_OnlyToClusterMembers()
    {
        var season = await CreateCurrentSeasonAsync();
        var clusterId = await ContentTestData.CreateClusterAsync(Db);
        var insider = await CreateUserAsync("insider", "insider@example.com");
        var outsider = await CreateUserAsync("outsider", "outsider@example.com");
        await ContentTestData.AddUserToClusterAsync(Db, insider.Id, clusterId, season.Id);

        await AddAsync(ContentNodeType.Page, "Geheim", visibility: ContentVisibility.Restricted, viewClusterIds: [clusterId]);

        CurrentServiceUserId = outsider.Id;
        (await _sut.GetMenuAsync()).ShouldBeEmpty();

        CurrentServiceUserId = insider.Id;
        (await _sut.GetMenuAsync()).Single().Label.ShouldBe("Geheim");
    }

    [Fact]
    public async Task GetMenuAsync_HidesBuiltInRoutes_TheCallerCannotOpen()
    {
        var tools = await AddAsync(ContentNodeType.Group, "Tools", slug: "tools");
        await AddAsync(ContentNodeType.BuiltIn, "Materiaal", tools, builtInRouteKey: "tools.material");
        await AddAsync(ContentNodeType.BuiltIn, "Profiel", builtInRouteKey: "profile", sortOrder: 1);
        await AddAsync(ContentNodeType.BuiltIn, "Onbekend", builtInRouteKey: "does-not-exist", sortOrder: 2);

        // Anonymous: no login → no profile, no permission → empty Tools group dropped.
        (await _sut.GetMenuAsync()).ShouldBeEmpty();

        // Logged in without permissions: profile only.
        await LogInAsync();
        (await _sut.GetMenuAsync()).Select(i => i.Label).ShouldBe(["Profiel"]);

        // With the route's permission the Tools group appears.
        CurrentUserPermissions.Add(BluePermission.MaterialView);
        var menu = await _sut.GetMenuAsync();
        menu.Select(i => i.Label).ShouldBe(["Tools", "Profiel"]);
        menu[0].Children.Single().Href.ShouldBe("/tools/material");
    }

    [Fact]
    public async Task GetMenuAsync_DropsGroupsWithoutVisibleChildren()
    {
        await AddAsync(ContentNodeType.Group, "Leeg", slug: "leeg");
        var nested = await AddAsync(ContentNodeType.Group, "Genest", slug: "genest", sortOrder: 1);
        await AddAsync(ContentNodeType.Group, "Ook leeg", nested, slug: "ook-leeg");

        (await _sut.GetMenuAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task GetMenuAsync_PassesIconsThrough_ForEveryNodeType()
    {
        var group = await AddAsync(ContentNodeType.Group, "Groep", icon: "folder");
        await AddAsync(ContentNodeType.Page, "Pagina", group, icon: "file-text");
        await AddAsync(ContentNodeType.BuiltIn, "Nieuws", group, builtInRouteKey: "news", sortOrder: 1, icon: "newspaper");
        await AddAsync(ContentNodeType.External, "KNRB", group, externalUrl: "https://knrb.nl", sortOrder: 2);

        var menu = await _sut.GetMenuAsync();
        menu.Single().Icon.ShouldBe("folder");
        menu.Single().Children.Select(c => c.Icon).ShouldBe(["file-text", "newspaper", null]);
    }

    [Fact]
    public async Task GetMenuAsync_NestsColumnGroups_AndDropsColumnsWithoutVisibleEntries()
    {
        var tools = await AddAsync(ContentNodeType.Group, "Tools", slug: "tools");
        var planning = await AddAsync(ContentNodeType.Group, "Planning", tools, slug: "planning", icon: "calendar-days");
        await AddAsync(ContentNodeType.BuiltIn, "Materiaal", planning, builtInRouteKey: "tools.material", icon: "ship");
        var website = await AddAsync(ContentNodeType.Group, "Website", tools, slug: "website", sortOrder: 1);
        await AddAsync(ContentNodeType.BuiltIn, "Pagina's", website, builtInRouteKey: "tools.pages");

        // No permissions: both columns empty → Tools gone too.
        await LogInAsync();
        (await _sut.GetMenuAsync()).ShouldBeEmpty();

        // Only material: Planning column remains, Website column dropped.
        CurrentUserPermissions.Add(BluePermission.MaterialView);
        var column = (await _sut.GetMenuAsync()).Single().Children.Single();
        column.Label.ShouldBe("Planning");
        column.Icon.ShouldBe("calendar-days");
        column.Href.ShouldBeNull();
        column.Children.Single().Href.ShouldBe("/tools/material");
        column.Children.Single().Icon.ShouldBe("ship");

        // Both: two columns in sort order.
        CurrentUserPermissions.Add(BluePermission.PagesManage);
        (await _sut.GetMenuAsync()).Single().Children.Select(c => c.Label).ShouldBe(["Planning", "Website"]);
    }

    [Fact]
    public async Task GetMenuAsync_OmitsNodesHiddenFromMenu_WithTheirSubtree_ButTheyStayViewable()
    {
        var hidden = await AddAsync(ContentNodeType.Page, "Landingspagina", showInMenu: false);
        var child = await AddAsync(ContentNodeType.Page, "Onderliggend", hidden);
        await AddAsync(ContentNodeType.Page, "Zichtbaar", sortOrder: 1);

        (await _sut.GetMenuAsync()).Select(i => i.Label).ShouldBe(["Zichtbaar"]);

        var context = await _access.GetContextAsync();
        context.CanView(hidden.Id).ShouldBeTrue();
        context.CanView(child.Id).ShouldBeTrue();
    }

    [Fact]
    public async Task CanEdit_IsInheritedFromAnEditorClusterOnAnyAncestor()
    {
        var season = await CreateCurrentSeasonAsync();
        var editors = await ContentTestData.CreateClusterAsync(Db);
        var editor = await CreateUserAsync("editor", "editor@example.com");
        var member = await CreateUserAsync("member", "member@example.com");
        await ContentTestData.AddUserToClusterAsync(Db, editor.Id, editors, season.Id);

        var over = await AddAsync(ContentNodeType.Group, "Over", editorClusterIds: [editors]);
        var bestuur = await AddAsync(ContentNodeType.Page, "Bestuur", over);
        var deep = await AddAsync(ContentNodeType.Page, "Notulen", bestuur, visibility: ContentVisibility.Restricted,
            viewClusterIds: [await ContentTestData.CreateClusterAsync(Db)]);
        var elsewhere = await AddAsync(ContentNodeType.Page, "Contact", sortOrder: 1);

        CurrentServiceUserId = editor.Id;
        var context = await _access.GetContextAsync();
        context.CanEdit(over.Id).ShouldBeTrue();
        context.CanEdit(deep.Id).ShouldBeTrue();
        context.CanView(deep.Id).ShouldBeTrue("editors can always view what they edit");
        context.CanEdit(elsewhere.Id).ShouldBeFalse();

        CurrentServiceUserId = member.Id;
        context = await _access.GetContextAsync();
        context.CanEdit(bestuur.Id).ShouldBeFalse();
        context.CanView(deep.Id).ShouldBeFalse();
    }

    [Fact]
    public async Task PagesManage_CanViewAndEditEverything()
    {
        var restricted = await AddAsync(ContentNodeType.Page, "Geheim", visibility: ContentVisibility.Restricted,
            viewClusterIds: [await ContentTestData.CreateClusterAsync(Db)]);

        await LogInAsync();
        CurrentUserPermissions.Add(BluePermission.PagesManage);

        var context = await _access.GetContextAsync();
        context.CanView(restricted.Id).ShouldBeTrue();
        context.CanEdit(restricted.Id).ShouldBeTrue();
    }

    [Fact]
    public async Task Anonymous_CannotEdit_EvenWithAnEditorClusterSet()
    {
        var page = await AddAsync(ContentNodeType.Page, "Pagina", editorClusterIds: [await ContentTestData.CreateClusterAsync(Db)]);

        var context = await _access.GetContextAsync();
        context.CanEdit(page.Id).ShouldBeFalse();
        context.CanView(page.Id).ShouldBeTrue();
    }

    [Fact]
    public void BuiltInRouteRegistry_KeysAndPathsAreUnique()
    {
        BuiltInRouteRegistry.All.Select(r => r.Key).ShouldBeUnique();
        BuiltInRouteRegistry.All.Select(r => r.Path).ShouldBeUnique();
        BuiltInRouteRegistry.Find("tools.pages")!.AnyOfPermissions.ShouldBe([BluePermission.PagesManage]);
    }

    private async Task LogInAsync()
    {
        var user = await CreateUserAsync($"user-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.com");
        CurrentServiceUserId = user.Id;
    }

    private Task<ContentNode> AddAsync(
        ContentNodeType type,
        string label,
        ContentNode? parent = null,
        string? slug = null,
        ContentVisibility visibility = ContentVisibility.Public,
        bool showInMenu = true,
        string? builtInRouteKey = null,
        string? externalUrl = null,
        int sortOrder = 0,
        IEnumerable<Guid>? viewClusterIds = null,
        IEnumerable<Guid>? editorClusterIds = null,
        string? icon = null) =>
        ContentTestData.AddNodeAsync(Db, type, label, parent, slug, visibility, showInMenu, builtInRouteKey, externalUrl,
            sortOrder, viewClusterIds, editorClusterIds, icon);
}
