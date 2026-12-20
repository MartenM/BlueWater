using System.Text.Json.Nodes;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Files;
using Bluewater.Infra.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bluewater.Infra.Context;

/// <summary>
/// Seeds the initial content tree: today's navbar recreated as tree nodes plus a few starter pages,
/// each with a published revision 1. Runs on every startup (development and production) but only
/// does anything while the ContentNodes table is completely empty, archived rows included, so it
/// never re-seeds a tree an admin has emptied.
/// BuiltIn route keys must exist in Bluewater.Core's BuiltInRouteRegistry (asserted by a test).
/// </summary>
public class ContentSeeder
{
    private static readonly string SeedImagesPath = Path.Combine(AppContext.BaseDirectory, "Seeding", "Data", "Images");

    private readonly BluewaterContext _context;
    private readonly IFileStorageService _fileStorage;
    private readonly IImageProcessingService _imageProcessing;
    private readonly ILogger<ContentSeeder> _logger;

    public ContentSeeder(
        BluewaterContext context,
        IFileStorageService fileStorage,
        IImageProcessingService imageProcessing,
        ILogger<ContentSeeder> logger)
    {
        _context = context;
        _fileStorage = fileStorage;
        _imageProcessing = imageProcessing;
        _logger = logger;
    }

    /// <param name="includeExamples">Also seed fictional example discounts; leave off in production.</param>
    public async Task SeedAsync(bool includeExamples = false)
    {
        if (await _context.ContentNodes.IgnoreQueryFilters().AnyAsync())
            return;

        _logger.LogInformation("Seeding content tree...");

        // Before any node is added: storing a file saves the context, which must not persist half a tree.
        var discounts = includeExamples ? await CreateExampleDiscountsAsync() : [];

        var now = DateTime.UtcNow;
        var sort = 0;

        // Actueel
        var actueel = Group("Actueel", "actueel", null, sort++);
        BuiltIn("Home", "home", actueel, 0);
        BuiltIn("Nieuws", "news", actueel, 1);
        BuiltIn("Agenda", "agenda", actueel, 2);
        BuiltIn("Foto's", "gallery", actueel, 3);
        BuiltIn("Inschrijvingen", "signup", actueel, 4);

        // Over
        var over = Group("Over", "over", null, sort++);
        Page("De Club", "de-club", over, 0, now, DeClubContent());
        Page("Bestuur", "bestuur", over, 1, now, await BestuurContentAsync());
        Page("Geschiedenis", "geschiedenis", over, 2, now, GeschiedenisContent());

        // Lidmaatschap
        var lidmaatschap = Group("Lidmaatschap", "lidmaatschap", null, sort++);
        Page("Word lid", "word-lid", lidmaatschap, 0, now, WordLidContent());
        Page("Contributie", "contributie", lidmaatschap, 1, now, ContributieContent());
        var kortingen = Page("Kortingen", "kortingen", lidmaatschap, 2, now, KortingenContent(discounts), ContentVisibility.Members);
        foreach (var (_, _, banner) in discounts)
        {
            banner.ContentNodeId = kortingen.Id;
            _context.PageAssets.Add(banner);
        }

        // Tools: every entry auto-hides for callers without the route's permission, a column group
        // disappears when none of its entries remain, and Tools itself disappears when all columns do.
        // The nested groups render as columns in the navbar dropdown.
        var tools = Group("Tools", "tools", null, sort++);
        (string Label, string Slug, string Icon, string[][] Entries)[] toolColumns =
        [
            ("Planning", "planning", "calendar-days",
            [
                ["Outing Planner", "tools.outing-planner", "sailboat"],
                ["Beschikbaarheid", "tools.availability-planner", "calendar-check"],
                ["Materiaalplanner", "tools.material-planner", "calendar-range"],
                ["Materiaalbeheer", "tools.material", "ship"],
            ]),
            ("Leden & Groepen", "leden-groepen", "users",
            [
                ["Gebruikers", "tools.users", "user"],
                ["Groepen", "tools.groups", "users-round"],
                ["Clusters", "tools.clusters", "network"],
                ["Examens", "tools.exams", "graduation-cap"],
                ["Inschrijvingen", "tools.signup", "clipboard-list"],
            ]),
            ("Website", "website", "globe",
            [
                ["Pagina's", "tools.pages", "file-text"],
                ["Uitgelicht", "tools.featured", "star"],
                ["Fotoalbums", "tools.gallery", "images"],
                ["Foto moderatie", "tools.gallery.moderation", "shield-check"],
                ["Mail", "tools.mail", "mail"],
                ["Instellingen", "tools.settings", "settings"],
            ]),
        ];
        for (var c = 0; c < toolColumns.Length; c++)
        {
            var (label, slug, icon, entries) = toolColumns[c];
            var column = Group(label, slug, tools, c, icon);
            for (var i = 0; i < entries.Length; i++)
                BuiltIn(entries[i][0], entries[i][1], column, i, entries[i][2]);
        }

        // Contact
        Page("Contact", "contact", null, sort, now, ContactContent());

        await _context.SaveChangesAsync();
    }

    // -------------------------------------------------------------------------
    // Node builders
    // -------------------------------------------------------------------------

    private ContentNode Group(string label, string slug, ContentNode? parent, int sortOrder, string? icon = null) =>
        Add(new ContentNode { Type = ContentNodeType.Group, MenuLabel = label, Slug = slug, Icon = icon }, parent, sortOrder);

    private void BuiltIn(string label, string routeKey, ContentNode parent, int sortOrder, string? icon = null) =>
        Add(new ContentNode { Type = ContentNodeType.BuiltIn, MenuLabel = label, BuiltInRouteKey = routeKey, Icon = icon }, parent, sortOrder);

    private ContentNode Page(string label, string slug, ContentNode? parent, int sortOrder, DateTime now, JsonObject content,
        ContentVisibility visibility = ContentVisibility.Public)
    {
        var page = Add(new ContentNode { Type = ContentNodeType.Page, MenuLabel = label, Slug = slug }, parent, sortOrder);
        page.Visibility = visibility;

        _context.PageRevisions.Add(new PageRevision
        {
            Id = Guid.NewGuid(),
            ContentNodeId = page.Id,
            Number = 1,
            Title = label,
            ContentJson = content.ToJsonString(),
            PublishedAt = now,
        });
        return page;
    }

    private ContentNode Add(ContentNode node, ContentNode? parent, int sortOrder)
    {
        node.Id = Guid.NewGuid();
        node.ParentId = parent?.Id;
        node.SortOrder = sortOrder;
        node.ShowInMenu = true;
        node.Visibility = ContentVisibility.Public;
        _context.ContentNodes.Add(node);
        return node;
    }

    // -------------------------------------------------------------------------
    // Page content (TipTap JSON)
    // -------------------------------------------------------------------------

    private static JsonObject DeClubContent() => Doc(
        H(2, "Welkom bij onze roeivereniging"),
        P("Wij zijn een gezellige roeivereniging voor iedereen die van het water houdt: van beginnende recreanten tot fanatieke wedstrijdroeiers. Vanuit ons botenhuis aan de rivier roeien we het hele jaar door, op doordeweekse avonden en in het weekend."),
        H(3, "Wat we doen"),
        Ul(
            "Recreatief roeien in vaste ploegen of vrij in te schrijven",
            "Wedstrijdroeien voor junioren en senioren",
            "Instructie en examens voor nieuwe leden",
            "Toertochten en clubactiviteiten door het jaar heen"),
        P("Kom gerust eens langs voor een kennismakingsles. Op zaterdagochtend staat er altijd iemand klaar om je rond te leiden."));

    private async Task<JsonObject> BestuurContentAsync()
    {
        var blocks = new List<JsonNode>
        {
            H(2, "Het bestuur"),
            P("Het bestuur zorgt voor de dagelijkse gang van zaken binnen de vereniging: van financiën en ledenadministratie tot het onderhoud van onze vloot. Heb je een vraag of idee? Spreek een van de bestuursleden aan of stuur een bericht via de contactpagina."),
        };

        var memberList = await FindBoardMemberListSettingsAsync();
        if (memberList != null)
        {
            blocks.Add(new JsonObject
            {
                ["type"] = "component",
                ["attrs"] = new JsonObject
                {
                    ["name"] = "memberList",
                    ["settings"] = memberList,
                },
            });
        }
        else
        {
            blocks.Add(P("De samenstelling van het bestuur wordt binnenkort op deze pagina bekendgemaakt."));
        }

        blocks.Add(P("De algemene ledenvergadering kiest het bestuur voor een termijn van twee jaar."));
        return Doc(blocks.ToArray());
    }

    /// <summary>
    /// Settings for a memberList component showing the board: a group named like "Bestuur"/"Board",
    /// or else a "Bestuursleden"-style role within a group of its category (as in the dev seed, where
    /// board members are the "Leden" group's members holding the board role). Null when neither exists.
    /// </summary>
    private async Task<JsonObject?> FindBoardMemberListSettingsAsync()
    {
        var boardGroup = await _context.UserGroups
            .Where(g => g.Name.ToLower().Contains("bestuur") || g.Name.ToLower().Contains("board"))
            .OrderBy(g => g.Name)
            .FirstOrDefaultAsync();

        if (boardGroup != null)
            return MemberListSettings(boardGroup.Id, null);

        var boardRole = await _context.UserGroupCategoryRoles
            .Where(r => r.NamePlural.ToLower().Contains("bestuur") || r.NamePlural.ToLower().Contains("board"))
            .OrderBy(r => r.SortOrder)
            .FirstOrDefaultAsync();

        if (boardRole == null)
            return null;

        // Prefer the group whose members actually hold the role; fall back to any group in the category.
        var groupId = await _context.UserGroupInstanceMembers
                .Where(m => m.UserGroupCategoryRoleId == boardRole.Id)
                .Select(m => (Guid?)m.UserGroupInstance.UserGroupId)
                .FirstOrDefaultAsync()
            ?? await _context.UserGroups
                .Where(g => g.UserGroupCategoryId == boardRole.UserGroupCategoryId)
                .OrderBy(g => g.Name)
                .Select(g => (Guid?)g.Id)
                .FirstOrDefaultAsync();

        return groupId == null ? null : MemberListSettings(groupId.Value, boardRole.Id);
    }

    private static JsonObject MemberListSettings(Guid groupId, Guid? roleId) => new()
    {
        ["groupId"] = groupId.ToString(),
        ["roleId"] = roleId?.ToString(),
        ["showPhoto"] = true,
        ["showRole"] = true,
    };

    private static JsonObject GeschiedenisContent() => Doc(
        H(2, "Onze geschiedenis"),
        P("De vereniging werd opgericht door een handvol enthousiaste roeiers die in een geleende vier met stuurman hun eerste halen maakten. Wat begon in een houten schuur aan de waterkant groeide uit tot een vereniging met een eigen botenhuis en een vloot van ruim twintig boten."),
        H(3, "Mijlpalen"),
        Ul(
            "De oprichting en de eerste eigen boot",
            "De bouw van het huidige botenhuis met krachthonk",
            "De eerste medailles op de nationale kampioenschappen",
            "De start van de jeugdafdeling"),
        P("Heb je oude foto's of verhalen over de vereniging? We horen het graag."));

    private static JsonObject WordLidContent() => Doc(
        H(2, "Lid worden"),
        P("Wil je ook het water op? Iedereen vanaf twaalf jaar is welkom, ervaring is niet nodig. Na je aanmelding volg je eerst een basisopleiding waarin je de techniek, de veiligheidsregels en de clubafspraken leert."),
        H(3, "Zo werkt het"),
        Ul(
            "Kom langs voor een gratis proefles op zaterdagochtend",
            "Meld je aan via het inschrijfformulier",
            "Volg de basisopleiding en haal je eerste roei-examen",
            "Roei mee met een vaste ploeg of schrijf je vrij in"),
        P("Bekijk de pagina Contributie voor de actuele tarieven."));

    private static JsonObject ContributieContent() => Doc(
        H(2, "Contributie"),
        P("De contributie wordt jaarlijks vastgesteld door de algemene ledenvergadering en per seizoen geïnd. Nieuwe leden betalen daarnaast eenmalig inschrijfgeld."),
        Ul(
            "Senioren: volledig lidmaatschap inclusief gebruik van de vloot",
            "Junioren (t/m 18 jaar): gereduceerd tarief",
            "Studenten: gereduceerd tarief op vertoon van een geldige studentenkaart",
            "Donateurs: vrijwillige bijdrage, zonder roeirechten"),
        P("Voor de actuele bedragen en betalingsregelingen kun je contact opnemen met de penningmeester."));

    private static JsonObject KortingenContent(List<(string Title, string Description, PageAsset Banner)> discounts) => Doc(
        P("Als lid van de vereniging profiteer je van kortingen bij verschillende bedrijven. Hieronder vind je het actuele aanbod."),
        new JsonObject
        {
            ["type"] = "discountList",
            ["attrs"] = new JsonObject
            {
                ["items"] = new JsonArray(discounts.Select(d => (JsonNode)new JsonObject
                {
                    ["title"] = d.Title,
                    ["description"] = d.Description,
                    ["assetId"] = d.Banner.Id.ToString(),
                }).ToArray()),
            },
        });

    private async Task<List<(string Title, string Description, PageAsset Banner)>> CreateExampleDiscountsAsync() =>
    [
        ("15% korting op roeikleding", "Bij Haal & Co krijg je 15% korting op de hele collectie roeikleding.\nGebruik de code ROEI15 bij het afrekenen.",
            await CreateBannerAsync("discount-clothing.png")),
        ("Gratis koffie bij je lunch", "Laat bij Café De Stuurman je lidmaatschap zien en krijg een gratis kop koffie bij elke lunch.",
            await CreateBannerAsync("discount-cafe.png")),
        ("10% korting op fysiotherapie", "Leden krijgen bij Fysio Bakboord 10% korting op hun eerste vijf behandelingen.\nVermeld je lidmaatschap bij het maken van een afspraak.",
            await CreateBannerAsync("discount-physio.png")),
    ];

    // Processed inline because PageAssetProcessingJob lives in Core, which Infra can't reach.
    private async Task<PageAsset> CreateBannerAsync(string fileName)
    {
        var bytes = await File.ReadAllBytesAsync(Path.Combine(SeedImagesPath, fileName));
        var processed = _imageProcessing.Process(new MemoryStream(bytes), watermarkPng: null);

        var id = Guid.NewGuid();
        var original = await _fileStorage.StoreAsync(FileCategory.PhotosFull, new MemoryStream(bytes), fileName, "image/png");
        var display = await _fileStorage.StoreAsync(FileCategory.PhotosDisplay, new MemoryStream(processed.Display), $"{id}-display.jpg", "image/jpeg");
        var thumbnail = await _fileStorage.StoreAsync(FileCategory.PhotosThumbnails, new MemoryStream(processed.Thumbnail), $"{id}-thumb.jpg", "image/jpeg");

        return new PageAsset
        {
            Id = id,
            Kind = PageAssetKind.Image,
            FileName = fileName,
            ContentType = "image/png",
            Size = bytes.Length,
            OriginalFileId = original.Id,
            DisplayFileId = display.Id,
            ThumbnailFileId = thumbnail.Id,
            Status = PageAssetStatus.Ready,
        };
    }

    private static JsonObject ContactContent() => Doc(
        H(2, "Contact"),
        P("Heb je een vraag over lidmaatschap, een proefles of iets anders? Neem gerust contact met ons op."),
        Ul(
            "Botenhuis: geopend op doordeweekse avonden en in het weekend",
            "Algemene vragen: via het secretariaat",
            "Lidmaatschap en contributie: via de penningmeester"),
        P("Je bent ook altijd welkom om op zaterdagochtend binnen te lopen."));

    private static JsonObject Doc(params JsonNode[] content) => new()
    {
        ["type"] = "doc",
        ["content"] = new JsonArray(content),
    };

    private static JsonObject H(int level, string text) => new()
    {
        ["type"] = "heading",
        ["attrs"] = new JsonObject { ["level"] = level },
        ["content"] = new JsonArray(Text(text)),
    };

    private static JsonObject P(string text) => new()
    {
        ["type"] = "paragraph",
        ["content"] = new JsonArray(Text(text)),
    };

    private static JsonObject Ul(params string[] items) => new()
    {
        ["type"] = "bulletList",
        ["content"] = new JsonArray(items.Select(i => (JsonNode)new JsonObject
        {
            ["type"] = "listItem",
            ["content"] = new JsonArray(P(i)),
        }).ToArray()),
    };

    private static JsonObject Text(string text) => new() { ["type"] = "text", ["text"] = text };
}
