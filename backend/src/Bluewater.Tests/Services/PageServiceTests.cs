using Bluewater.Domain.Models.Files;
using System.Text.Json;
using Bluewater.Core.Dto.Content;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Services.Abstractions;
using Bluewater.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using static Bluewater.Tests.TestSupport.ContentTestData;

namespace Bluewater.Tests.Services;

public class PageServiceTests : SqliteServiceTestBase
{
    private readonly IPageService _sut;

    public PageServiceTests()
    {
        _sut = GetService<IPageService>();
    }

    // --- viewing ---------------------------------------------------------------------------------

    [Fact]
    public async Task GetByPathAsync_ReturnsPublishedPage_WithBreadcrumbsAndChildren()
    {
        var over = await AddNodeAsync(Db, ContentNodeType.Group, "Over", slug: "over");
        var club = await AddNodeAsync(Db, ContentNodeType.Page, "De Club", over, slug: "club");
        var sub = await AddNodeAsync(Db, ContentNodeType.Page, "Historie", club, slug: "historie");
        await AddNodeAsync(Db, ContentNodeType.Page, "Concept", club, slug: "concept"); // never published
        await AddNodeAsync(Db, ContentNodeType.External, "Bond", club, externalUrl: "https://example.org");
        await AddRevisionAsync(Db, club.Id, Doc("eerste"), "Oud");
        await AddRevisionAsync(Db, club.Id, Doc("tweede"), "Onze club");
        await AddRevisionAsync(Db, sub.Id, Doc("x"));

        var result = await _sut.GetByPathAsync("/over/club/");

        result.RedirectTo.ShouldBeNull();
        var page = result.Page!;
        page.Title.ShouldBe("Onze club");
        page.Path.ShouldBe("/page/over/club");
        page.Content.GetRawText().ShouldContain("tweede");
        page.IsPublished.ShouldBeTrue();
        page.CanEdit.ShouldBeFalse();
        page.HasDraft.ShouldBeFalse();
        page.Breadcrumbs.Select(b => (b.Label, b.Href)).ShouldBe([("Over", null), ("De Club", "/page/over/club")]);
        page.Children.Select(c => c.Label).ShouldBe(["Bond", "Historie"], ignoreOrder: true);
    }

    [Fact]
    public async Task GetByPathAsync_NotFound_ForUnknownPathGroupOrUnpublishedPage()
    {
        await AddNodeAsync(Db, ContentNodeType.Group, "Over", slug: "over");
        await AddNodeAsync(Db, ContentNodeType.Page, "Nieuw", slug: "nieuw");

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetByPathAsync("bestaat-niet"));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetByPathAsync("over"));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetByPathAsync("nieuw"));
    }

    [Fact]
    public async Task GetByPathAsync_UnpublishedPage_IsShownEmptyToEditors()
    {
        await AddNodeAsync(Db, ContentNodeType.Page, "Nieuw", slug: "nieuw");
        await LogInAsync(BluePermission.PagesManage);

        var page = (await _sut.GetByPathAsync("nieuw")).Page!;

        page.IsPublished.ShouldBeFalse();
        page.CanEdit.ShouldBeTrue();
    }

    [Fact]
    public async Task GetByPathAsync_MembersOnly_RequiresLogin()
    {
        var leden = await AddNodeAsync(Db, ContentNodeType.Page, "Leden", slug: "leden", visibility: ContentVisibility.Members);
        var kind = await AddNodeAsync(Db, ContentNodeType.Page, "Kind", leden, slug: "kind", visibility: ContentVisibility.Public);
        await AddRevisionAsync(Db, leden.Id, Doc("x"));
        await AddRevisionAsync(Db, kind.Id, Doc("y"));

        await Should.ThrowAsync<UnauthorizedAccessException>(() => _sut.GetByPathAsync("leden"));
        // A public child is still narrowed by its members-only parent.
        await Should.ThrowAsync<UnauthorizedAccessException>(() => _sut.GetByPathAsync("leden/kind"));

        await LogInAsync();
        (await _sut.GetByPathAsync("leden/kind")).Page.ShouldNotBeNull();
    }

    [Fact]
    public async Task GetByPathAsync_Restricted_IsNotFoundForLoggedInNonMember()
    {
        var cluster = await CreateClusterAsync(Db);
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Bestuur", slug: "bestuur",
            visibility: ContentVisibility.Restricted, viewClusterIds: [cluster]);
        await AddRevisionAsync(Db, page.Id, Doc("geheim"));

        await Should.ThrowAsync<UnauthorizedAccessException>(() => _sut.GetByPathAsync("bestuur"));

        var user = await LogInAsync();
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetByPathAsync("bestuur"));

        var season = await CreateCurrentSeasonAsync();
        await AddUserToClusterAsync(Db, user.Id, cluster, season.Id);
        (await _sut.GetByPathAsync("bestuur")).Page.ShouldNotBeNull();
    }

    [Fact]
    public async Task GetByPathAsync_FollowsLiveRedirect_AndIgnoresExpiredOne()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Bestuur", slug: "bestuur");
        await AddRevisionAsync(Db, page.Id, Doc("x"));
        Db.PageRedirects.AddRange(
            new PageRedirect { Id = Guid.NewGuid(), OldPath = "over/bestuur", ContentNodeId = page.Id, CreatedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddDays(10) },
            new PageRedirect { Id = Guid.NewGuid(), OldPath = "oud/bestuur", ContentNodeId = page.Id, CreatedAt = DateTime.UtcNow.AddMonths(-2), ExpiresAt = DateTime.UtcNow.AddDays(-1) });
        await Db.SaveChangesAsync();

        var result = await _sut.GetByPathAsync("over/bestuur");
        result.Page.ShouldBeNull();
        result.RedirectTo.ShouldBe("/page/bestuur");

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetByPathAsync("oud/bestuur"));
    }

    [Fact]
    public async Task GetByPathAsync_ResolvesComponentData_KeyedByDocumentOrder()
    {
        var (groupId, _, _) = await CreateGroupWithMembersAsync();
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Bestuur", slug: "bestuur");
        await AddRevisionAsync(Db, page.Id, DocOf(
            """{"type":"paragraph","content":[{"type":"text","text":"intro"}]}""",
            MemberListBlock(groupId),
            """{"type":"blockquote","content":[COMPONENT]}""".Replace("COMPONENT", MemberListBlock(groupId, showRole: false))));

        var page2 = (await _sut.GetByPathAsync("bestuur")).Page!;

        page2.ComponentData.Keys.ShouldBe(["0", "1"], ignoreOrder: true);
        page2.ComponentData["0"].MemberList!.Members.Count.ShouldBe(2);
        page2.ComponentData["1"].MemberList!.ShowRole.ShouldBeFalse();
        page2.ComponentData["1"].MemberList!.Members.ShouldAllBe(m => m.RoleName == null);
    }

    // --- drafts & revisions ------------------------------------------------------------------------

    [Fact]
    public async Task DraftPublishRestoreDiscard_Flow()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina", slug: "pagina");
        await LogInAsync(BluePermission.PagesManage);

        var draft = await _sut.SaveDraftAsync(page.Id, Request("Versie 1", Doc("een")));
        draft.HasDraft.ShouldBeTrue();
        draft.IsPublished.ShouldBeFalse();

        var first = await _sut.PublishAsync(page.Id);
        first.Number.ShouldBe(1);
        (await _sut.GetDraftAsync(page.Id)).HasDraft.ShouldBeFalse();

        await _sut.SaveDraftAsync(page.Id, Request("Versie 2", Doc("twee")));
        // Published content is unchanged until publishing.
        (await _sut.GetByPathAsync("pagina")).Page!.Title.ShouldBe("Versie 1");
        (await _sut.GetByPathAsync("pagina")).Page!.HasDraft.ShouldBeTrue();
        (await _sut.PublishAsync(page.Id)).Number.ShouldBe(2);

        var revisions = await _sut.ListRevisionsAsync(page.Id);
        revisions.Select(r => (r.Number, r.IsCurrent)).ShouldBe([(2, true), (1, false)]);

        var restored = await _sut.RestoreRevisionToDraftAsync(page.Id, first.Id);
        restored.HasDraft.ShouldBeTrue();
        restored.Title.ShouldBe("Versie 1");
        restored.Content.GetRawText().ShouldContain("een");

        var discarded = await _sut.DiscardDraftAsync(page.Id);
        discarded.HasDraft.ShouldBeFalse();
        discarded.Title.ShouldBe("Versie 2");

        await Should.ThrowAsync<BlueValidationException>(() => _sut.PublishAsync(page.Id));
    }

    [Fact]
    public async Task SaveDraftAsync_SameAsPublished_ClearsDraft()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        await LogInAsync(BluePermission.PagesManage);
        await _sut.SaveDraftAsync(page.Id, Request("Titel", Doc("x")));
        await _sut.PublishAsync(page.Id);

        var draft = await _sut.SaveDraftAsync(page.Id, Request("Titel", Doc("x")));

        draft.HasDraft.ShouldBeFalse();
    }

    [Fact]
    public async Task SaveDraftAsync_StoresNormalizedContent_AndRejectsInvalidContent()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        await LogInAsync(BluePermission.PagesManage);

        await _sut.SaveDraftAsync(page.Id, Request("Titel",
            DocOf("""{"type":"paragraph","attrs":{"textAlign":"left"},"content":[{"type":"text","text":"x"}]}""")));
        Db.ChangeTracker.Clear();
        (await Db.ContentNodes.FindAsync(page.Id))!.DraftContentJson!.ShouldNotContain("textAlign");

        await Should.ThrowAsync<BlueValidationException>(() =>
            _sut.SaveDraftAsync(page.Id, Request("Titel", DocOf("""{"type":"script"}"""))));
        await Should.ThrowAsync<FluentValidation.ValidationException>(() =>
            _sut.SaveDraftAsync(page.Id, Request("", Doc("x"))));
    }

    [Fact]
    public async Task EditOperations_AreNotFound_ForNonEditors()
    {
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Pagina");
        await LogInAsync();

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.SaveDraftAsync(page.Id, Request("x", Doc("x"))));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetDraftAsync(page.Id));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.PublishAsync(page.Id));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.ListRevisionsAsync(page.Id));
    }

    [Fact]
    public async Task EditorClusterOnAncestor_CanEditAndPublishDescendantPage()
    {
        var cluster = await CreateClusterAsync(Db);
        var over = await AddNodeAsync(Db, ContentNodeType.Group, "Over", editorClusterIds: [cluster]);
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Bestuur", over);
        var user = await LogInAsync();
        var season = await CreateCurrentSeasonAsync();
        await AddUserToClusterAsync(Db, user.Id, cluster, season.Id);

        await _sut.SaveDraftAsync(page.Id, Request("Bestuur", Doc("x")));
        var revision = await _sut.PublishAsync(page.Id);

        revision.Number.ShouldBe(1);
    }

    [Fact]
    public async Task GetDraftPreviewAsync_RendersWorkingCopyWithComponentData()
    {
        var (groupId, _, _) = await CreateGroupWithMembersAsync();
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Bestuur");
        await LogInAsync(BluePermission.PagesManage);
        await _sut.SaveDraftAsync(page.Id, Request("Concept", DocOf(MemberListBlock(groupId))));

        var preview = await _sut.GetDraftPreviewAsync(page.Id);

        preview.Title.ShouldBe("Concept");
        preview.IsPublished.ShouldBeFalse();
        preview.ComponentData["0"].MemberList!.Members.Count.ShouldBe(2);
    }

    [Fact]
    public async Task GetRevisionAsync_IncludesComponentData_AndIsScopedToPage()
    {
        var (groupId, _, _) = await CreateGroupWithMembersAsync();
        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Bestuur");
        var other = await AddNodeAsync(Db, ContentNodeType.Page, "Ander");
        var revision = await AddRevisionAsync(Db, page.Id, DocOf(MemberListBlock(groupId)));
        await LogInAsync(BluePermission.PagesManage);

        (await _sut.GetRevisionAsync(page.Id, revision.Id)).ComponentData.ShouldContainKey("0");
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetRevisionAsync(other.Id, revision.Id));
    }

    // --- member pictures -----------------------------------------------------------------------------

    [Fact]
    public async Task GetMemberPictureAsync_OnlyForMembersShownOnTheViewablePage()
    {
        var (groupId, withPhoto, outsider) = await CreateGroupWithMembersAsync();
        var file = await GetService<IFileStorageService>().StoreAsync(FileCategory.PhotosFull, new MemoryStream([1, 2, 3]), "p.jpg", "image/jpeg");
        withPhoto.ProfilePictureFileId = file.Id;
        outsider.ProfilePictureFileId = file.Id;
        await Db.SaveChangesAsync();

        var page = await AddNodeAsync(Db, ContentNodeType.Page, "Bestuur");
        await AddRevisionAsync(Db, page.Id, DocOf(MemberListBlock(groupId)));
        var hidden = await AddNodeAsync(Db, ContentNodeType.Page, "Foto's uit", slug: "uit");
        await AddRevisionAsync(Db, hidden.Id, DocOf(MemberListBlock(groupId, showPhoto: false)));

        var (_, content) = await _sut.GetMemberPictureAsync(page.Id, withPhoto.Id);
        await content.DisposeAsync();

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetMemberPictureAsync(page.Id, outsider.Id));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetMemberPictureAsync(hidden.Id, withPhoto.Id));
    }

    // --- helpers ---------------------------------------------------------------------------------------

    private static SavePageDraftRequest Request(string title, string json)
    {
        using var doc = JsonDocument.Parse(json);
        return new SavePageDraftRequest(title, doc.RootElement.Clone());
    }

    private async Task<Domain.Models.BlueUser> LogInAsync(params BluePermission[] permissions)
    {
        var user = await CreateUserAsync($"user-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.com");
        CurrentServiceUserId = user.Id;
        foreach (var p in permissions) CurrentUserPermissions.Add(p);
        return user;
    }

    /// <summary>A group with two current-season members (the first with a role) plus a user outside it.</summary>
    private async Task<(Guid GroupId, Domain.Models.BlueUser Member, Domain.Models.BlueUser Outsider)> CreateGroupWithMembersAsync()
    {
        var season = await Db.AppSettings.AnyAsync() ? null : await CreateCurrentSeasonAsync();
        var seasonId = season?.Id ?? Db.AppSettings.Select(s => s.CurrentSeasonId).First();

        var category = new UserGroupCategory { Id = Guid.NewGuid(), Name = "Cat", Description = "" };
        var role = new UserGroupCategoryRole { Id = Guid.NewGuid(), UserGroupCategoryId = category.Id, NamePlural = "Voorzitters", NameMasculine = "Voorzitter" };
        var group = new UserGroup { Id = Guid.NewGuid(), Name = "Bestuur", Description = "", UserGroupCategoryId = category.Id };
        var instance = new UserGroupInstance { Id = Guid.NewGuid(), UserGroupId = group.Id, SeasonId = seasonId };
        Db.UserGroupCategories.Add(category);
        Db.UserGroupCategoryRoles.Add(role);
        Db.UserGroups.Add(group);
        Db.UserGroupInstances.Add(instance);

        var a = await CreateUserAsync($"a-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.com");
        var b = await CreateUserAsync($"b-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.com");
        var outsider = await CreateUserAsync($"o-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.com");
        Db.UserGroupInstanceMembers.Add(new UserGroupInstanceMember { UserGroupInstanceId = instance.Id, UserId = a.Id, UserGroupCategoryRoleId = role.Id });
        Db.UserGroupInstanceMembers.Add(new UserGroupInstanceMember { UserGroupInstanceId = instance.Id, UserId = b.Id });
        await Db.SaveChangesAsync();

        return (group.Id, a, outsider);
    }
}
