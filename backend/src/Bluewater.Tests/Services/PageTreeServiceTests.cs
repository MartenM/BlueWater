using Bluewater.Core.Dto.Content;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Services.Content;
using Bluewater.Domain.Models.Content;
using Bluewater.Tests.TestSupport;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class PageTreeServiceTests : SqliteServiceTestBase
{
    private readonly IPageTreeService _sut;

    public PageTreeServiceTests()
    {
        _sut = GetService<IPageTreeService>();
    }

    // -------------------------------------------------------------------------
    // Create
    // -------------------------------------------------------------------------

    [Fact]
    public async Task CreateAsync_AppendsPageUnderParent_WithEmptyDraft()
    {
        var over = await AddAsync(ContentNodeType.Group, "Over", slug: "over");
        await AddAsync(ContentNodeType.Page, "De Club", over, slug: "de-club", sortOrder: 4);

        var dto = await _sut.CreateAsync(PageRequest("Bestuur", "bestuur", over.Id));

        dto.ParentId.ShouldBe(over.Id);
        dto.Path.ShouldBe("/page/over/bestuur");
        dto.SortOrder.ShouldBe(5);
        dto.IsPublished.ShouldBeFalse();
        dto.HasDraft.ShouldBeTrue();

        var entity = await Db.ContentNodes.SingleAsync(n => n.Id == dto.Id);
        entity.DraftTitle.ShouldBe("Bestuur");
        entity.DraftContentJson.ShouldBe(PageTreeService.EmptyDocumentJson);
    }

    [Fact]
    public async Task CreateAsync_StoresBuiltInAndExternalWithoutSlug()
    {
        var builtIn = await _sut.CreateAsync(new CreateContentNodeRequest(
            null, ContentNodeType.BuiltIn, "Agenda", "ignored", true, ContentVisibility.Public, "agenda", null, null, null));
        var external = await _sut.CreateAsync(new CreateContentNodeRequest(
            null, ContentNodeType.External, "KNRB", null, true, ContentVisibility.Public, null, "https://knrb.nl", null, null));

        builtIn.Slug.ShouldBeNull();
        builtIn.Path.ShouldBe("/agenda");
        external.Path.ShouldBe("https://knrb.nl");
    }

    [Fact]
    public async Task CreateAndUpdate_StoreIcon_AndClearItWhenBlank()
    {
        var created = await _sut.CreateAsync(new CreateContentNodeRequest(
            null, ContentNodeType.Group, "Planning", "planning", true, ContentVisibility.Public, null, null, null, null, Icon: "calendar-days"));
        created.Icon.ShouldBe("calendar-days");
        (await Db.ContentNodes.SingleAsync(n => n.Id == created.Id)).Icon.ShouldBe("calendar-days");

        var updated = await _sut.UpdateSettingsAsync(created.Id, new UpdateContentNodeSettingsRequest(
            "Planning", "planning", true, ContentVisibility.Public, null, null, null, null, false, Icon: "ship"));
        updated.Icon.ShouldBe("ship");

        var cleared = await _sut.UpdateSettingsAsync(created.Id, new UpdateContentNodeSettingsRequest(
            "Planning", "planning", true, ContentVisibility.Public, null, null, null, null, false, Icon: ""));
        cleared.Icon.ShouldBeNull();
        (await Db.ContentNodes.SingleAsync(n => n.Id == created.Id)).Icon.ShouldBeNull();
    }

    [Theory]
    [InlineData("Ship")]
    [InlineData("ship icon")]
    [InlineData("-ship")]
    [InlineData("ship--wheel")]
    [InlineData("ship-")]
    public async Task CreateAndUpdate_RejectInvalidIconNames(string icon)
    {
        await Should.ThrowAsync<ValidationException>(() => _sut.CreateAsync(new CreateContentNodeRequest(
            null, ContentNodeType.Group, "Groep", "groep", true, ContentVisibility.Public, null, null, null, null, Icon: icon)));

        var group = await AddAsync(ContentNodeType.Group, "Groep", slug: "groep");
        await Should.ThrowAsync<ValidationException>(() => _sut.UpdateSettingsAsync(group.Id, new UpdateContentNodeSettingsRequest(
            "Groep", "groep", true, ContentVisibility.Public, null, null, null, null, false, Icon: icon)));
    }

    [Fact]
    public async Task CreateAsync_RejectsIconLongerThan64Characters()
    {
        await Should.ThrowAsync<ValidationException>(() => _sut.CreateAsync(new CreateContentNodeRequest(
            null, ContentNodeType.Group, "Groep", "groep", true, ContentVisibility.Public, null, null, null, null, Icon: new string('a', 65))));
    }

    [Fact]
    public async Task CreateAsync_StoresViewClustersOnlyForRestrictedNodes()
    {
        var clusterId = await ContentTestData.CreateClusterAsync(Db);

        var restricted = await _sut.CreateAsync(PageRequest("Geheim", "geheim", null, ContentVisibility.Restricted, [clusterId]));
        var members = await _sut.CreateAsync(PageRequest("Leden", "leden", null, ContentVisibility.Members, [clusterId]));

        restricted.ViewClusterIds.ShouldBe([clusterId]);
        members.ViewClusterIds.ShouldBeEmpty();
    }

    [Fact]
    public async Task CreateAsync_RejectsWideningVisibilityUnderParent()
    {
        var members = await AddAsync(ContentNodeType.Group, "Leden", visibility: ContentVisibility.Members);

        var ex = await Should.ThrowAsync<BlueValidationException>(() =>
            _sut.CreateAsync(PageRequest("Open", "open", members.Id, ContentVisibility.Public)));
        ex.Reason.ShouldContain("wider");

        // Equal or narrower is fine.
        await _sut.CreateAsync(PageRequest("Ook leden", "ook-leden", members.Id, ContentVisibility.Members));
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateSlugAmongSiblings_ButAllowsItElsewhere()
    {
        var over = await AddAsync(ContentNodeType.Group, "Over", slug: "over");
        await AddAsync(ContentNodeType.Page, "Bestuur", over, slug: "bestuur");

        await Should.ThrowAsync<BlueValidationException>(() => _sut.CreateAsync(PageRequest("Bestuur 2", "bestuur", over.Id)));

        var root = await _sut.CreateAsync(PageRequest("Bestuur", "bestuur", null));
        root.Path.ShouldBe("/page/bestuur");
    }

    [Theory]
    [InlineData("Hoofdletters")]
    [InlineData("met spatie")]
    [InlineData("a/b")]
    public async Task CreateAsync_RejectsInvalidSlugFormat(string slug)
    {
        await Should.ThrowAsync<ValidationException>(() => _sut.CreateAsync(PageRequest("Pagina", slug, null)));
    }

    [Fact]
    public async Task CreateAsync_RejectsMissingTypeSpecificFields()
    {
        await Should.ThrowAsync<BlueValidationException>(() => _sut.CreateAsync(PageRequest("Zonder slug", null, null)));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.CreateAsync(new CreateContentNodeRequest(
            null, ContentNodeType.BuiltIn, "Onbekend", null, true, ContentVisibility.Public, "nope", null, null, null)));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.CreateAsync(new CreateContentNodeRequest(
            null, ContentNodeType.External, "Leeg", null, true, ContentVisibility.Public, null, null, null, null)));
        await Should.ThrowAsync<ValidationException>(() => _sut.CreateAsync(new CreateContentNodeRequest(
            null, ContentNodeType.External, "FTP", null, true, ContentVisibility.Public, null, "ftp://example.org", null, null)));
    }

    [Fact]
    public async Task CreateAsync_RejectsRestrictedWithoutClusters_AndUnknownClusters()
    {
        await Should.ThrowAsync<ValidationException>(() =>
            _sut.CreateAsync(PageRequest("Geheim", "geheim", null, ContentVisibility.Restricted)));
        await Should.ThrowAsync<ValidationException>(() =>
            _sut.CreateAsync(PageRequest("Geheim", "geheim", null, ContentVisibility.Restricted, [Guid.NewGuid()])));
    }

    [Fact]
    public async Task CreateAsync_RejectsChildrenUnderLinkNodes_AndUnknownParents()
    {
        var link = await AddAsync(ContentNodeType.BuiltIn, "Nieuws", builtInRouteKey: "news");

        await Should.ThrowAsync<BlueValidationException>(() => _sut.CreateAsync(PageRequest("Kind", "kind", link.Id)));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.CreateAsync(PageRequest("Kind", "kind", Guid.NewGuid())));
    }

    // -------------------------------------------------------------------------
    // Update settings
    // -------------------------------------------------------------------------

    [Fact]
    public async Task UpdateSettingsAsync_UpdatesFieldsAndSyncsClusters()
    {
        var a = await ContentTestData.CreateClusterAsync(Db);
        var b = await ContentTestData.CreateClusterAsync(Db);
        var page = await AddAsync(ContentNodeType.Page, "Oud", slug: "oud",
            visibility: ContentVisibility.Restricted, viewClusterIds: [a], editorClusterIds: [a]);

        var dto = await _sut.UpdateSettingsAsync(page.Id, new UpdateContentNodeSettingsRequest(
            "Nieuw", "nieuw", false, ContentVisibility.Restricted, null, null, [b], [a, b], false));

        dto.MenuLabel.ShouldBe("Nieuw");
        dto.Path.ShouldBe("/page/nieuw");
        dto.ShowInMenu.ShouldBeFalse();
        dto.ViewClusterIds.ShouldBe([b]);
        dto.EditorClusterIds.ShouldBe([a, b], ignoreOrder: true);

        // Removed relation rows are soft-deleted, not hard-deleted.
        var removed = await Db.ContentNodeViewClusters.IgnoreQueryFilters()
            .SingleAsync(c => c.ContentNodeId == page.Id && c.MemberClusterId == a);
        removed.DeletedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task UpdateSettingsAsync_RejectsWideningAndDuplicateSlug_AndThrowsNotFound()
    {
        var members = await AddAsync(ContentNodeType.Group, "Leden", slug: "leden", visibility: ContentVisibility.Members);
        var page = await AddAsync(ContentNodeType.Page, "Pagina", members, slug: "pagina", visibility: ContentVisibility.Members);
        await AddAsync(ContentNodeType.Page, "Bezet", members, slug: "bezet", visibility: ContentVisibility.Members);

        await Should.ThrowAsync<BlueValidationException>(() => _sut.UpdateSettingsAsync(page.Id, Settings("Pagina", "pagina", ContentVisibility.Public)));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.UpdateSettingsAsync(page.Id, Settings("Pagina", "bezet", ContentVisibility.Members)));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.UpdateSettingsAsync(Guid.NewGuid(), Settings("X", "x", ContentVisibility.Public)));
    }

    [Fact]
    public async Task UpdateSettingsAsync_CreatesRedirectsForSubtreePages_OnlyWhenOptedIn()
    {
        var over = await AddAsync(ContentNodeType.Group, "Over", slug: "over");
        var bestuur = await AddAsync(ContentNodeType.Page, "Bestuur", over, slug: "bestuur");

        await _sut.UpdateSettingsAsync(over.Id, Settings("Over", "over-ons", ContentVisibility.Public, createRedirect: false));
        (await Db.PageRedirects.CountAsync()).ShouldBe(0);

        await _sut.UpdateSettingsAsync(over.Id, Settings("Over", "vereniging", ContentVisibility.Public, createRedirect: true));

        // Groups aren't browsable, so only the page gets a redirect.
        var redirect = await Db.PageRedirects.SingleAsync();
        redirect.OldPath.ShouldBe("over-ons/bestuur");
        redirect.ContentNodeId.ShouldBe(bestuur.Id);
        (redirect.ExpiresAt - redirect.CreatedAt).ShouldBe(PageTreeService.RedirectLifetime);
    }

    // -------------------------------------------------------------------------
    // Move
    // -------------------------------------------------------------------------

    [Fact]
    public async Task MoveAsync_ReordersWithinParent()
    {
        var a = await AddAsync(ContentNodeType.Page, "A", sortOrder: 0);
        var b = await AddAsync(ContentNodeType.Page, "B", sortOrder: 1);
        var c = await AddAsync(ContentNodeType.Page, "C", sortOrder: 2);

        await _sut.MoveAsync(c.Id, new MoveContentNodeRequest(null, 0, false));

        (await _sut.GetTreeAsync()).Select(n => n.MenuLabel).ShouldBe(["C", "A", "B"]);
    }

    [Fact]
    public async Task MoveAsync_MovesUnderNewParent_AtIndex_AndCreatesRedirectWhenOptedIn()
    {
        var over = await AddAsync(ContentNodeType.Group, "Over", slug: "over");
        await AddAsync(ContentNodeType.Page, "Eerste", over, slug: "eerste", sortOrder: 0);
        await AddAsync(ContentNodeType.Page, "Laatste", over, slug: "laatste", sortOrder: 1);
        var page = await AddAsync(ContentNodeType.Page, "Bestuur", slug: "bestuur", sortOrder: 1);
        var child = await AddAsync(ContentNodeType.Page, "Notulen", page, slug: "notulen");

        await _sut.MoveAsync(page.Id, new MoveContentNodeRequest(over.Id, 1, true));

        var tree = await _sut.GetTreeAsync();
        tree.Single().Children.Select(n => n.MenuLabel).ShouldBe(["Eerste", "Bestuur", "Laatste"]);

        var redirects = await Db.PageRedirects.ToListAsync();
        redirects.Select(r => (r.OldPath, r.ContentNodeId)).ShouldBe(
            [("bestuur", page.Id), ("bestuur/notulen", child.Id)], ignoreOrder: true);
    }

    [Fact]
    public async Task MoveAsync_DoesNotCreateRedirects_WhenNotOptedIn()
    {
        var over = await AddAsync(ContentNodeType.Group, "Over", slug: "over");
        var page = await AddAsync(ContentNodeType.Page, "Bestuur", slug: "bestuur", sortOrder: 1);

        await _sut.MoveAsync(page.Id, new MoveContentNodeRequest(over.Id, 0, false));

        (await Db.PageRedirects.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task MoveAsync_RejectsCycles()
    {
        var top = await AddAsync(ContentNodeType.Group, "Top", slug: "top");
        var middle = await AddAsync(ContentNodeType.Page, "Midden", top);
        var bottom = await AddAsync(ContentNodeType.Page, "Onder", middle);

        await Should.ThrowAsync<BlueValidationException>(() => _sut.MoveAsync(top.Id, new MoveContentNodeRequest(bottom.Id, 0, false)));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.MoveAsync(top.Id, new MoveContentNodeRequest(top.Id, 0, false)));
    }

    [Fact]
    public async Task MoveAsync_RejectsWideningAndSlugClash_UnderNewParent()
    {
        var members = await AddAsync(ContentNodeType.Group, "Leden", slug: "leden", visibility: ContentVisibility.Members);
        await AddAsync(ContentNodeType.Page, "Info", members, slug: "info", visibility: ContentVisibility.Members);
        var publicPage = await AddAsync(ContentNodeType.Page, "Open", slug: "open", sortOrder: 1);
        var clash = await AddAsync(ContentNodeType.Page, "Info", slug: "info", visibility: ContentVisibility.Members, sortOrder: 2);

        await Should.ThrowAsync<BlueValidationException>(() => _sut.MoveAsync(publicPage.Id, new MoveContentNodeRequest(members.Id, 0, false)));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.MoveAsync(clash.Id, new MoveContentNodeRequest(members.Id, 0, false)));
    }

    // -------------------------------------------------------------------------
    // Archive / restore
    // -------------------------------------------------------------------------

    [Fact]
    public async Task ArchiveAsync_SoftDeletesWholeSubtreeAsOneBatch()
    {
        var user = await CreateUserAsync();
        CurrentServiceUserId = user.Id;

        var over = await AddAsync(ContentNodeType.Group, "Over", slug: "over");
        var bestuur = await AddAsync(ContentNodeType.Page, "Bestuur", over);
        var notulen = await AddAsync(ContentNodeType.Page, "Notulen", bestuur);
        var contact = await AddAsync(ContentNodeType.Page, "Contact", sortOrder: 1);

        await _sut.ArchiveAsync(over.Id);

        (await Db.ContentNodes.Select(n => n.Id).ToListAsync()).ShouldBe([contact.Id]);

        var archived = await Db.ContentNodes.IgnoreQueryFilters().Where(n => n.DeletedAt != null).ToListAsync();
        archived.Select(n => n.Id).ShouldBe([over.Id, bestuur.Id, notulen.Id], ignoreOrder: true);
        archived.Select(n => n.ArchiveBatchId).Distinct().Count().ShouldBe(1);

        var batch = (await _sut.ListArchivedAsync()).Single();
        batch.RootNodeId.ShouldBe(over.Id);
        batch.RootLabel.ShouldBe("Over");
        batch.NodeCount.ShouldBe(3);
        batch.ArchivedByUserId.ShouldBe(user.Id);
        batch.OriginalParentAvailable.ShouldBeTrue();
    }

    [Fact]
    public async Task ArchiveAsync_ThrowsNotFound_ForUnknownOrAlreadyArchivedNode()
    {
        var page = await AddAsync(ContentNodeType.Page, "Pagina");
        await _sut.ArchiveAsync(page.Id);

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.ArchiveAsync(page.Id));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.ArchiveAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task RestoreAsync_RestoresSubtreeUnderOriginalParent()
    {
        var over = await AddAsync(ContentNodeType.Group, "Over", slug: "over");
        var bestuur = await AddAsync(ContentNodeType.Page, "Bestuur", over, slug: "bestuur");
        var notulen = await AddAsync(ContentNodeType.Page, "Notulen", bestuur, slug: "notulen");
        await _sut.ArchiveAsync(bestuur.Id);
        var batchId = (await _sut.ListArchivedAsync()).Single().BatchId;

        await _sut.RestoreAsync(batchId, new RestoreContentBatchRequest(true, null));

        var tree = await _sut.GetTreeAsync();
        tree.Single().Children.Single().Children.Single().Path.ShouldBe("/page/over/bestuur/notulen");
        (await _sut.ListArchivedAsync()).ShouldBeEmpty();
        (await Db.ContentNodes.SingleAsync(n => n.Id == notulen.Id)).ArchiveBatchId.ShouldBeNull();
    }

    [Fact]
    public async Task RestoreAsync_RequiresNewParent_WhenOriginalParentIsGone()
    {
        var over = await AddAsync(ContentNodeType.Group, "Over", slug: "over");
        var bestuur = await AddAsync(ContentNodeType.Page, "Bestuur", over, slug: "bestuur");
        var elders = await AddAsync(ContentNodeType.Group, "Elders", slug: "elders", sortOrder: 1);

        await _sut.ArchiveAsync(bestuur.Id); // batch 1: the page
        await _sut.ArchiveAsync(over.Id);    // batch 2: its (now empty) parent

        var pageBatch = (await _sut.ListArchivedAsync()).Single(b => b.RootNodeId == bestuur.Id);
        pageBatch.OriginalParentAvailable.ShouldBeFalse();
        pageBatch.OriginalParentLabel.ShouldBe("Over");

        await Should.ThrowAsync<BlueValidationException>(() =>
            _sut.RestoreAsync(pageBatch.BatchId, new RestoreContentBatchRequest(true, null)));

        await _sut.RestoreAsync(pageBatch.BatchId, new RestoreContentBatchRequest(false, elders.Id));

        var restored = (await _sut.GetTreeAsync()).Single().Children.Single();
        restored.Id.ShouldBe(bestuur.Id);
        restored.Path.ShouldBe("/page/elders/bestuur");
    }

    [Fact]
    public async Task RestoreAsync_RejectsSlugClashAtTarget_AndThrowsNotFoundForUnknownBatch()
    {
        var page = await AddAsync(ContentNodeType.Page, "Bestuur", slug: "bestuur");
        await _sut.ArchiveAsync(page.Id);
        await AddAsync(ContentNodeType.Page, "Nieuw bestuur", slug: "bestuur");
        var batchId = (await _sut.ListArchivedAsync()).Single().BatchId;

        await Should.ThrowAsync<BlueValidationException>(() => _sut.RestoreAsync(batchId, new RestoreContentBatchRequest(true, null)));
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.RestoreAsync(Guid.NewGuid(), new RestoreContentBatchRequest(true, null)));
    }

    [Fact]
    public async Task ArchivedPage_HidesItsAssets_UntilRestored()
    {
        var page = await AddAsync(ContentNodeType.Page, "Pagina");
        var file = new Domain.Models.Files.StoredFile { Id = Guid.NewGuid(), OriginalFileName = "a.jpg", Extension = "jpg", ContentType = "image/jpeg" };
        Db.StoredFiles.Add(file);
        Db.PageAssets.Add(new PageAsset
        {
            Id = Guid.NewGuid(), ContentNodeId = page.Id, Kind = PageAssetKind.Image, FileName = "a.jpg",
            ContentType = "image/jpeg", OriginalFileId = file.Id,
        });
        await Db.SaveChangesAsync();

        await _sut.ArchiveAsync(page.Id);
        (await Db.PageAssets.CountAsync()).ShouldBe(0);

        await _sut.RestoreAsync((await _sut.ListArchivedAsync()).Single().BatchId, new RestoreContentBatchRequest(true, null));
        (await Db.PageAssets.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public void ListBuiltInRoutes_ReturnsRegistry()
    {
        _sut.ListBuiltInRoutes().Select(r => r.Key).ShouldBe(BuiltInRouteRegistry.All.Select(r => r.Key));
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static CreateContentNodeRequest PageRequest(
        string label, string? slug, Guid? parentId,
        ContentVisibility visibility = ContentVisibility.Public, List<Guid>? viewClusterIds = null) =>
        new(parentId, ContentNodeType.Page, label, slug, true, visibility, null, null, viewClusterIds, null);

    private static UpdateContentNodeSettingsRequest Settings(
        string label, string? slug, ContentVisibility visibility, bool createRedirect = false) =>
        new(label, slug, true, visibility, null, null, null, null, createRedirect);

    private Task<ContentNode> AddAsync(
        ContentNodeType type,
        string label,
        ContentNode? parent = null,
        string? slug = null,
        ContentVisibility visibility = ContentVisibility.Public,
        string? builtInRouteKey = null,
        int sortOrder = 0,
        IEnumerable<Guid>? viewClusterIds = null,
        IEnumerable<Guid>? editorClusterIds = null) =>
        ContentTestData.AddNodeAsync(Db, type, label, parent, slug, visibility, true, builtInRouteKey, null,
            sortOrder, viewClusterIds, editorClusterIds);
}
