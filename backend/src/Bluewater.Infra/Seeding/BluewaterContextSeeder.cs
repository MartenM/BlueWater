using Bluewater.Domain.Models.Files;
using System.Security.Cryptography;
using Bogus;
using Bluewater.Domain.Models;
using Bluewater.Domain.Models.Agenda;
using Bluewater.Domain.Models.Clusters;
using Bluewater.Domain.Models.Exams;
using Bluewater.Domain.Models.Featured;
using Bluewater.Domain.Models.Material;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Domain.Models.Mail;
using Bluewater.Domain.Models.News;
using Bluewater.Domain.Models.Signup;
using Bluewater.Infra.Options;
using Bluewater.Infra.Services.Abstractions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Bluewater.Infra.Context;

public class BluewaterContextSeeder
{
    private static readonly string SeedImagesPath = Path.Combine(AppContext.BaseDirectory, "Seeding", "Data", "Images");
    private static readonly string SeedPhotosPath = Path.Combine(AppContext.BaseDirectory, "Seeding", "Data", "Photos");
    private const int FakerSeed = 42;

    public BluewaterContextSeeder(
        BluewaterContext context,
        UserManager<BlueUser> userManager,
        IFileStorageService fileStorageService,
        IImageProcessingService imageProcessingService,
        ILogger<BluewaterContextSeeder> logger,
        IOptions<SeedingOptions> options)
    {
        _context = context;
        _userManager = userManager;
        _fileStorageService = fileStorageService;
        _imageProcessingService = imageProcessingService;
        _logger = logger;
        _options = options.Value;
    }

    private readonly BluewaterContext _context;
    private readonly UserManager<BlueUser> _userManager;
    private readonly IFileStorageService _fileStorageService;
    private readonly IImageProcessingService _imageProcessingService;
    private readonly ILogger<BluewaterContextSeeder> _logger;
    private readonly SeedingOptions _options;

    public async Task SeedDevelopmentAsync()
    {
        if (_context.Users.Any())
        {
            _logger.LogInformation("No database seeding. Users already exists.");
            await EnsureAllPermissionsSeededAsync();
            await EnsureRequiredTransactionalMailTemplatesSeededAsync();
            return;
        }

        _logger.LogInformation("Seeding database...");

        var faker = new Faker("nl") { Random = new Randomizer(FakerSeed) };

        var adminUser = await CreateAdminUserAsync(string.IsNullOrEmpty(_options.AdminPassword) ? "admin" : _options.AdminPassword);
        var memberUsers = await CreateMemberUsersAsync(faker, count: 20);

        var season = CreateSeason();
        var examTypes = CreateExamTypes();
        var manufacturers = CreateManufacturers();
        var equipmentTypes = CreateEquipmentTypes();
        CreateEquipment(equipmentTypes, manufacturers, examTypes);

        var (generalCategory, trainingCategory) = CreateGroupCategories();
        var (membersGroup, maintainersGroup, seniorsGroup, juniorsGroup) = CreateGroups(generalCategory, trainingCategory);
        CreateGroupInstances(season, adminUser, memberUsers, membersGroup, maintainersGroup, seniorsGroup, juniorsGroup, faker);

        CreateUserExams(faker, memberUsers, examTypes);
        var alleLedenCluster = CreateMemberClusters(generalCategory, trainingCategory, membersGroup, seniorsGroup, juniorsGroup);
        var openDayPost = await CreateNewsAsync();
        CreateFeaturedPin(openDayPost);
        CreateAgendaItems();
        var watermark = await CreateGalleryWatermarkAsync();
        var sunsetPhotos = await CreateSunsetAlbumAsync(watermark);
        CreateSignups(faker, adminUser, memberUsers, alleLedenCluster);
        var defaultLayoutId = CreateDefaultMailLayoutAndTemplate();
        await EnsureRequiredTransactionalMailTemplatesSeededAsync(defaultLayoutId);

        await _context.SaveChangesAsync();

        await CreatePhotoModerationAsync(sunsetPhotos, adminUser, memberUsers);
    }

    public async Task SeedProductionAsync()
    {
        if (_context.Users.Any())
        {
            _logger.LogInformation("No production database seeding. A user already exists.");
            await EnsureAllPermissionsSeededAsync();
            await EnsureRequiredTransactionalMailTemplatesSeededAsync();
            return;
        }

        _logger.LogInformation("Seeding production database...");

        var adminPassword = GenerateSecurePassword();
        var adminUser = await CreateAdminUserAsync(adminPassword);
        Console.WriteLine($"Generated admin password: {adminPassword}");

        var season = CreateSeason();

        var generalCategory = _context.UserGroupCategories.Add(new UserGroupCategory
        {
            Name = "General",
            Description = "General group category.",
        }).Entity;

        var administratorsGroup = _context.UserGroups.Add(new UserGroup
        {
            Name = "Administrators",
            Description = "Administrators with access to all site functionality.",
            UserGroupCategoryId = generalCategory.Id,
            Permissions = Enum.GetValues<BluePermission>()
                .Select(p => new UserGroupPermission { Id = Guid.NewGuid(), Permission = p })
                .ToList(),
        }).Entity;

        _context.UserGroupInstances.Add(new UserGroupInstance
        {
            UserGroupId = administratorsGroup.Id,
            SeasonId = season.Id,
            Members = [new UserGroupInstanceMember { UserId = adminUser.Id }],
        });

        _context.NewsPosts.Add(new NewsPost
        {
            Id = Guid.NewGuid(),
            Title = "Welcome",
            ShortText = "Welcome to your new installation. This news item confirms that the site has been set up successfully.",
            MembersOnly = false,
        });

        await EnsureRequiredTransactionalMailTemplatesSeededAsync();
        await _context.SaveChangesAsync();
    }

    // Ensures every RequiredTransactionalMailTemplates entry exists as a MailTemplate row, so the
    // application's hardcoded name lookups (e.g. UserService.WelcomeMailTemplateName) always
    // resolve without an operator having to hand-create them. Runs on every startup — like
    // EnsureAllPermissionsSeededAsync — so an existing deployment picks up a newly-added required
    // template after an upgrade, not just on first install. Never touches an already-seeded
    // template's content: MailTemplateService blocks renaming/deleting Transactional templates,
    // but editing subject/body/layout/sender is intentionally still allowed via the admin UI.
    private async Task EnsureRequiredTransactionalMailTemplatesSeededAsync(Guid? preferredDefaultLayoutId = null)
    {
        var existingNames = await _context.MailTemplates
            .Where(x => x.Kind == MailTemplateKind.Transactional)
            .Select(x => x.Name)
            .ToListAsync();
        var existingSet = existingNames.ToHashSet(StringComparer.Ordinal);

        var missing = RequiredTransactionalMailTemplates.All
            .Where(d => !existingSet.Contains(d.Name))
            .ToList();

        if (missing.Count == 0) return;

        var defaultLayoutId = preferredDefaultLayoutId ?? await _context.MailLayouts
            .Where(x => x.Name == "default")
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync();

        foreach (var definition in missing)
        {
            _context.MailTemplates.Add(new MailTemplate
            {
                Id = Guid.NewGuid(),
                Name = definition.Name,
                Kind = MailTemplateKind.Transactional,
                SubjectTemplate = definition.SubjectTemplate,
                BodyMarkdown = definition.BodyMarkdown,
                DefaultLayoutId = defaultLayoutId,
            });
        }

        await _context.SaveChangesAsync();
    }

    // Ensures the "all permissions" group always has every BluePermission value.
    // Runs on every startup so new enum values are picked up without a DB reset.
    private async Task EnsureAllPermissionsSeededAsync()
    {
        var allPermissions = Enum.GetValues<BluePermission>().ToHashSet();

        var groups = await _context.UserGroups
            .Include(g => g.Permissions)
            .Where(g => g.Name == "Beheerders" || g.Name == "Administrators")
            .ToListAsync();

        if (groups.Count == 0) return;

        bool changed = false;
        foreach (var group in groups)
        {
            var existing = group.Permissions.Select(p => p.Permission).ToHashSet();
            foreach (var permission in allPermissions.Except(existing))
            {
                // Add via the DbSet, not the navigation collection: a client-generated (non-default)
                // Guid key added through navigation fixup gets state-detected as Modified rather than
                // Added, since EF assumes a non-default key means the row already exists.
                var newPermission = new UserGroupPermission { Id = Guid.NewGuid(), UserGroupId = group.Id, Permission = permission };
                _context.UserGroupPermissions.Add(newPermission);
                changed = true;
            }
        }

        if (changed)
            await _context.SaveChangesAsync();
    }

    private async Task<BlueUser> CreateAdminUserAsync(string password)
    {
        var user = new BlueUser
        {
            Email = "admin@example.com",
            UserName = "admin",
            EmailConfirmed = true,
            Firstname = "Admin",
            SurnamePrefix = "der",
            Surname = "Localhost",
            DateOfBirth = new DateOnly(1990, 1, 1),
            Gender = BlueUserSex.Unknown,
            PhoneNumber = "+31612345678",
        };
        VerifyResult(await _userManager.CreateAsync(user, password));

        var saved = await _userManager.FindByNameAsync("admin") ?? throw new Exception("Admin user not found");

        using var stream = new MemoryStream(LoadSeedImage("example-user-profile.png"));
        var stored = await _fileStorageService.StoreAsync(FileCategory.ProfilePictures, stream, "example-user-profile.png", "image/png");
        saved.ProfilePictureFileId = stored.Id;

        return saved;
    }

    private async Task<List<BlueUser>> CreateMemberUsersAsync(Faker faker, int count)
    {
        var userFaker = new Faker<BlueUser>("nl")
            .UseSeed(FakerSeed)
            .RuleFor(u => u.Firstname, f => f.Name.FirstName())
            .RuleFor(u => u.SurnamePrefix, f => f.PickRandom("", "", "", "van", "de", "van de", "van den"))
            .RuleFor(u => u.Surname, f => f.Name.LastName())
            .RuleFor(u => u.EmailConfirmed, _ => true)
            .RuleFor(u => u.DateOfBirth, f => DateOnly.FromDateTime(f.Date.Between(
                new DateTime(1975, 1, 1), new DateTime(2007, 12, 31))))
            .RuleFor(u => u.Gender, f => f.PickRandom<BlueUserSex>())
            .RuleFor(u => u.PhoneNumber, f => f.Phone.PhoneNumber("+316########"))
            .RuleFor(u => u.Address, f => new BlueAddress
            {
                Address = f.Address.StreetAddress(),
                City = f.Address.City(),
                Zip = f.Address.ZipCode("#### ??"),
            });

        var users = new List<BlueUser>();
        foreach (var template in userFaker.Generate(count))
        {
            var username = $"{template.Firstname.ToLower()}.{template.Surname.ToLower()}".Replace(" ", "") + $"-{faker.Random.Int(1000, 9999)}";
            template.UserName = username;
            template.Email = $"{username}@example.com";

            VerifyResult(await _userManager.CreateAsync(template, "Password1!"));
            var saved = await _userManager.FindByNameAsync(username) ?? throw new Exception($"User {username} not found after creation");
            users.Add(saved);
        }

        return users;
    }

    private BlueSeason CreateSeason()
    {
        var year = DateTime.Now.Year;
        var season = _context.Seasons.Add(new BlueSeason
        {
            StartDate = new DateOnly(year, 6, 1),
            EndDate = new DateOnly(year + 1, 5, 31),
        }).Entity;

        _context.AppSettings.Add(new BlueAppSettings
        {
            CurrentSeasonId = season.Id,
            MaterialPlannerStartHour = 6,
            MaterialPlannerEndHour = 23,
        });

        return season;
    }

    private List<ExamType> CreateExamTypes()
    {
        var types = new[]
        {
            new ExamType { Id = Guid.NewGuid(), Name = "Basisopleiding", Description = "Introductie tot roeien: techniek, veiligheid en clubregels." },
            new ExamType { Id = Guid.NewGuid(), Name = "Scullen", Description = "Basis sculltechniek voor het roeien in een skiff of dubbel-twee." },
            new ExamType { Id = Guid.NewGuid(), Name = "Stuurman", Description = "Vaartechniek en verantwoordelijkheden als stuurman bij een gesteurd vaartuig." },
            new ExamType { Id = Guid.NewGuid(), Name = "Veiligheid op het water", Description = "Capsize-training, reddingsprocedures en EHBO op het water." },
        };

        _context.ExamTypes.AddRange(types);
        return types.ToList();
    }

    private List<Manufacturer> CreateManufacturers()
    {
        var list = new[]
        {
            new Manufacturer { Id = Guid.NewGuid(), Name = "Empacher" },
            new Manufacturer { Id = Guid.NewGuid(), Name = "Filippi" },
            new Manufacturer { Id = Guid.NewGuid(), Name = "WinTech Racing" },
            new Manufacturer { Id = Guid.NewGuid(), Name = "Concept2" },
            new Manufacturer { Id = Guid.NewGuid(), Name = "Croker" },
        };

        _context.Manufacturers.AddRange(list);
        return list.ToList();
    }

    private List<EquipmentType> CreateEquipmentTypes()
    {
        var list = new[]
        {
            new EquipmentType { Id = Guid.NewGuid(), Code = "1x",  Name = "Skiff",              Scull = true,  Coxed = false, RowersCount = 1, ShowInMaterialPlanner = true, ShowInOutingPlanner = true },
            new EquipmentType { Id = Guid.NewGuid(), Code = "2x",  Name = "Dubbel-twee",        Scull = true,  Coxed = false, RowersCount = 2, ShowInMaterialPlanner = true, ShowInOutingPlanner = true },
            new EquipmentType { Id = Guid.NewGuid(), Code = "2-",  Name = "Twee zonder",        Scull = false, Coxed = false, RowersCount = 2, ShowInMaterialPlanner = true, ShowInOutingPlanner = true },
            new EquipmentType { Id = Guid.NewGuid(), Code = "4x",  Name = "Vier dubbel",        Scull = true,  Coxed = false, RowersCount = 4, ShowInMaterialPlanner = true, ShowInOutingPlanner = true },
            new EquipmentType { Id = Guid.NewGuid(), Code = "4-",  Name = "Vier zonder",        Scull = false, Coxed = false, RowersCount = 4, ShowInMaterialPlanner = true, ShowInOutingPlanner = true },
            new EquipmentType { Id = Guid.NewGuid(), Code = "4+",  Name = "Vier met stuurman",  Scull = false, Coxed = true,  RowersCount = 4, ShowInMaterialPlanner = true, ShowInOutingPlanner = true },
            new EquipmentType { Id = Guid.NewGuid(), Code = "8+",  Name = "Acht",               Scull = false, Coxed = true,  RowersCount = 8, ShowInMaterialPlanner = true, ShowInOutingPlanner = true },
            new EquipmentType { Id = Guid.NewGuid(), Code = "riem-scull", Name = "Scullriemen", Scull = true,  Coxed = false, RowersCount = 0 },
            new EquipmentType { Id = Guid.NewGuid(), Code = "riem-boord", Name = "Boordriemen", Scull = false, Coxed = false, RowersCount = 0 },
        };

        _context.EquipmentTypes.AddRange(list);
        return list.ToList();
    }

    private void CreateEquipment(
        List<EquipmentType> types,
        List<Manufacturer> manufacturers,
        List<ExamType> examTypes)
    {
        var empacher  = manufacturers.Single(m => m.Name == "Empacher");
        var filippi   = manufacturers.Single(m => m.Name == "Filippi");
        var wintech   = manufacturers.Single(m => m.Name == "WinTech Racing");

        var type8     = types.Single(t => t.Code == "8+");
        var type4x    = types.Single(t => t.Code == "4x");
        var type4min  = types.Single(t => t.Code == "4-");
        var type4plus = types.Single(t => t.Code == "4+");
        var type2x    = types.Single(t => t.Code == "2x");
        var type1x    = types.Single(t => t.Code == "1x");

        var typeScullOars = types.Single(t => t.Code == "riem-scull");
        var typeSweepOars = types.Single(t => t.Code == "riem-boord");
        var concept2 = manufacturers.Single(m => m.Name == "Concept2");
        var croker = manufacturers.Single(m => m.Name == "Croker");

        var scullenExam = examTypes.Single(e => e.Name == "Scullen");
        var stuurmanExam = examTypes.Single(e => e.Name == "Stuurman");

        var boats = new[]
        {
            new Equipment { Id = Guid.NewGuid(), Name = "De Sterke",      EquipmentTypeId = type8.Id,    ManufacturerId = empacher.Id, RequiredExamTypeId = stuurmanExam.Id, RowersWeight = 700, RowersWeightMax = 840, DateBuild = new DateOnly(2018, 3, 1),  DateBought = new DateOnly(2018, 6, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "De Vlugge",      EquipmentTypeId = type8.Id,    ManufacturerId = filippi.Id,  RequiredExamTypeId = stuurmanExam.Id, RowersWeight = 700, RowersWeightMax = 840, DateBuild = new DateOnly(2021, 2, 1),  DateBought = new DateOnly(2021, 5, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Maas",           EquipmentTypeId = type4x.Id,   ManufacturerId = empacher.Id, RequiredExamTypeId = scullenExam.Id,  RowersWeight = 320, RowersWeightMax = 380, DateBuild = new DateOnly(2019, 4, 1),  DateBought = new DateOnly(2019, 7, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Rijn",           EquipmentTypeId = type4x.Id,   ManufacturerId = wintech.Id,  RequiredExamTypeId = scullenExam.Id,  RowersWeight = 320, RowersWeightMax = 380, DateBuild = new DateOnly(2020, 3, 1),  DateBought = new DateOnly(2020, 6, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Ijssel",         EquipmentTypeId = type4min.Id,  ManufacturerId = filippi.Id,  RowersWeight = 280, RowersWeightMax = 340, DateBuild = new DateOnly(2017, 5, 1),  DateBought = new DateOnly(2017, 8, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Vecht",          EquipmentTypeId = type4plus.Id, ManufacturerId = wintech.Id,  RequiredExamTypeId = stuurmanExam.Id, RowersWeight = 280, RowersWeightMax = 360, DateBuild = new DateOnly(2016, 6, 1),  DateBought = new DateOnly(2016, 9, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Alpha",          EquipmentTypeId = type2x.Id,   ManufacturerId = empacher.Id, RequiredExamTypeId = scullenExam.Id,  RowersWeight = 140, RowersWeightMax = 180, DateBuild = new DateOnly(2022, 1, 1),  DateBought = new DateOnly(2022, 4, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Beta",           EquipmentTypeId = type2x.Id,   ManufacturerId = empacher.Id, RequiredExamTypeId = scullenExam.Id,  RowersWeight = 140, RowersWeightMax = 180, DateBuild = new DateOnly(2022, 1, 1),  DateBought = new DateOnly(2022, 4, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Gamma",          EquipmentTypeId = type2x.Id,   ManufacturerId = wintech.Id,  RequiredExamTypeId = scullenExam.Id,  FreelyBookable = true, DateBuild = new DateOnly(2015, 9, 1), DateBought = new DateOnly(2016, 1, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Delta",          EquipmentTypeId = type1x.Id,   ManufacturerId = empacher.Id, RequiredExamTypeId = scullenExam.Id,  FreelyBookable = true, DateBuild = new DateOnly(2023, 2, 1), DateBought = new DateOnly(2023, 5, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Epsilon",        EquipmentTypeId = type1x.Id,   ManufacturerId = filippi.Id,  RequiredExamTypeId = scullenExam.Id,  FreelyBookable = true, DateBuild = new DateOnly(2020, 7, 1), DateBought = new DateOnly(2020, 10, 1) },
            new Equipment { Id = Guid.NewGuid(), Name = "Zeta", EquipmentTypeId = type1x.Id, ManufacturerId = wintech.Id, OutOfOrder = true, DateBuild = new DateOnly(2010, 1, 1), DateBought = new DateOnly(2010, 4, 1), DateSold = new DateOnly(2024, 1, 1) },
        };

        _context.Equipment.AddRange(boats);

        // Every boat has its own oar set, linked as a child of the boat.
        var oars = boats.Select(boat =>
        {
            var isScull = types.Single(t => t.Id == boat.EquipmentTypeId).Scull;
            return new Equipment
            {
                Id = Guid.NewGuid(),
                Name = $"Riemen {boat.Name}",
                EquipmentTypeId = isScull ? typeScullOars.Id : typeSweepOars.Id,
                ManufacturerId = isScull ? concept2.Id : croker.Id,
                ParentEquipmentId = boat.Id,
            };
        });
        _context.Equipment.AddRange(oars);
    }

    private (UserGroupCategory general, UserGroupCategory training) CreateGroupCategories()
    {
        var general = _context.UserGroupCategories.Add(new UserGroupCategory
        {
            Name = "Algemeen",
            Description = "Algemene ledengroepen.",
            Roles = new List<UserGroupCategoryRole>
            {
                new() { Id = Guid.NewGuid(), SortOrder = 1, NamePlural = "Leden",          NameMasculine = "Lid",          NameFeminine = "Lid" },
                new() { Id = Guid.NewGuid(), SortOrder = 2, NamePlural = "Bestuursleden",   NameMasculine = "Bestuurslid",  NameFeminine = "Bestuurslid" },
            },
        }).Entity;

        var training = _context.UserGroupCategories.Add(new UserGroupCategory
        {
            Name = "Training",
            Description = "Trainingsgroepen per niveau.",
            Roles = new List<UserGroupCategoryRole>
            {
                new() { Id = Guid.NewGuid(), SortOrder = 1, NamePlural = "Sporters",  NameMasculine = "Sporter",  NameFeminine = "Sportster" },
                new() { Id = Guid.NewGuid(), SortOrder = 2, NamePlural = "Coaches",   NameMasculine = "Coach",    NameFeminine = "Coach" },
                new() { Id = Guid.NewGuid(), SortOrder = 3, NamePlural = "Trainers",  NameMasculine = "Trainer",  NameFeminine = "Trainster" },
            },
        }).Entity;

        return (general, training);
    }

    private (UserGroup members, UserGroup maintainers, UserGroup seniors, UserGroup juniors) CreateGroups(
        UserGroupCategory general, UserGroupCategory training)
    {
        var members = _context.UserGroups.Add(new UserGroup
        {
            Name = "Leden",
            Description = "Actieve leden van de vereniging.",
            UserGroupCategoryId = general.Id,
        }).Entity;

        var maintainers = _context.UserGroups.Add(new UserGroup
        {
            Name = "Beheerders",
            Description = "Beheerders met toegang tot alle sitefunctionaliteiten.",
            UserGroupCategoryId = general.Id,
            Permissions = Enum.GetValues<BluePermission>()
                .Select(p => new UserGroupPermission { Id = Guid.NewGuid(), Permission = p })
                .ToList(),
        }).Entity;

        var seniors = _context.UserGroups.Add(new UserGroup
        {
            Name = "Senioren",
            Description = "Seniorentrainingsgroep.",
            UserGroupCategoryId = training.Id,
            Permissions = [new UserGroupPermission { Id = Guid.NewGuid(), Permission = BluePermission.OutingPlannerUse }],
        }).Entity;

        var juniors = _context.UserGroups.Add(new UserGroup
        {
            Name = "Junioren",
            Description = "Juniorentrainingsgroep (t/m 18 jaar).",
            UserGroupCategoryId = training.Id,
            Permissions = [new UserGroupPermission { Id = Guid.NewGuid(), Permission = BluePermission.OutingPlannerUse }],
        }).Entity;

        return (members, maintainers, seniors, juniors);
    }

    private void CreateGroupInstances(
        BlueSeason season,
        BlueUser adminUser,
        List<BlueUser> memberUsers,
        UserGroup membersGroup,
        UserGroup maintainersGroup,
        UserGroup seniorsGroup,
        UserGroup juniorsGroup,
        Faker faker)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        var allMemberIds = memberUsers.Select(u => u.Id).ToList();
        var cutoff = today.AddYears(-18);
        var seniorIds = memberUsers.Where(u => u.DateOfBirth <= cutoff).Select(u => u.Id).ToList();
        var juniorIds = memberUsers.Where(u => u.DateOfBirth > cutoff).Select(u => u.Id).ToList();

        _context.UserGroupInstances.Add(new UserGroupInstance
        {
            UserGroupId = membersGroup.Id,
            SeasonId = season.Id,
            Members = allMemberIds
                .Concat([adminUser.Id])
                .Select(id => new UserGroupInstanceMember { UserId = id })
                .ToList(),
        });

        _context.UserGroupInstances.Add(new UserGroupInstance
        {
            UserGroupId = maintainersGroup.Id,
            SeasonId = season.Id,
            Members = [new UserGroupInstanceMember { UserId = adminUser.Id }],
        });

        _context.UserGroupInstances.Add(new UserGroupInstance
        {
            UserGroupId = seniorsGroup.Id,
            SeasonId = season.Id,
            Members = seniorIds.Select(id => new UserGroupInstanceMember { UserId = id }).ToList(),
        });

        if (juniorIds.Count > 0)
        {
            _context.UserGroupInstances.Add(new UserGroupInstance
            {
                UserGroupId = juniorsGroup.Id,
                SeasonId = season.Id,
                Members = juniorIds.Select(id => new UserGroupInstanceMember { UserId = id }).ToList(),
            });
        }
    }

    private void CreateUserExams(Faker faker, List<BlueUser> users, List<ExamType> examTypes)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var basisExam = examTypes.Single(e => e.Name == "Basisopleiding");
        var scullenExam = examTypes.Single(e => e.Name == "Scullen");
        var stuurmanExam = examTypes.Single(e => e.Name == "Stuurman");
        var veiligheid = examTypes.Single(e => e.Name == "Veiligheid op het water");

        var exams = new List<UserExam>();

        foreach (var user in users)
        {
            // Everyone has the basis exam
            exams.Add(new UserExam
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                ExamTypeId = basisExam.Id,
                ObtainedAt = today.AddDays(-faker.Random.Int(180, 1000)),
            });

            // ~70% have scullen
            if (faker.Random.Bool(0.7f))
            {
                exams.Add(new UserExam
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    ExamTypeId = scullenExam.Id,
                    ObtainedAt = today.AddDays(-faker.Random.Int(60, 800)),
                });
            }

            // ~40% have stuurman
            if (faker.Random.Bool(0.4f))
            {
                exams.Add(new UserExam
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    ExamTypeId = stuurmanExam.Id,
                    ObtainedAt = today.AddDays(-faker.Random.Int(30, 600)),
                });
            }

            // ~50% have veiligheid
            if (faker.Random.Bool(0.5f))
            {
                exams.Add(new UserExam
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    ExamTypeId = veiligheid.Id,
                    ObtainedAt = today.AddDays(-faker.Random.Int(30, 700)),
                });
            }
        }

        _context.UserExams.AddRange(exams);
    }

    private MemberCluster CreateMemberClusters(
        UserGroupCategory generalCategory,
        UserGroupCategory trainingCategory,
        UserGroup membersGroup,
        UserGroup seniorsGroup,
        UserGroup juniorsGroup)
    {
        var alleLeden = new MemberCluster
        {
            Id = Guid.NewGuid(),
            Name = "Alle leden",
            Description = "Alle actieve leden van de vereniging.",
            Criteria =
            [
                new MemberClusterCriterion
                {
                    Id = Guid.NewGuid(),
                    Type = ClusterCriterionType.Group,
                    UserGroupId = membersGroup.Id,
                },
            ],
        };

        _context.MemberClusters.AddRange(
            alleLeden,
            new MemberCluster
            {
                Id = Guid.NewGuid(),
                Name = "Senioren",
                Description = "Seniorentrainingsgroep.",
                Criteria =
                [
                    new MemberClusterCriterion
                    {
                        Id = Guid.NewGuid(),
                        Type = ClusterCriterionType.Group,
                        UserGroupId = seniorsGroup.Id,
                    },
                ],
            },
            new MemberCluster
            {
                Id = Guid.NewGuid(),
                Name = "Junioren",
                Description = "Juniorentrainingsgroep.",
                Criteria =
                [
                    new MemberClusterCriterion
                    {
                        Id = Guid.NewGuid(),
                        Type = ClusterCriterionType.Group,
                        UserGroupId = juniorsGroup.Id,
                    },
                ],
            },
            new MemberCluster
            {
                Id = Guid.NewGuid(),
                Name = "Training (alle groepen)",
                Description = "Alle leden die deelnemen aan een trainingsgroep.",
                Criteria =
                [
                    new MemberClusterCriterion
                    {
                        Id = Guid.NewGuid(),
                        Type = ClusterCriterionType.GroupCategory,
                        UserGroupCategoryId = trainingCategory.Id,
                    },
                ],
            }
        );

        return alleLeden;
    }

    // Dev-only default: gives new local installs a ready-to-use layout/template pair instead of
    // an empty mail admin section. Not seeded in SeedProductionAsync since the logo URL below is
    // a local dev host and the branding is Gyas-specific — a real install should author its own.
    private Guid CreateDefaultMailLayoutAndTemplate()
    {
        var layout = new MailLayout
        {
            Id = Guid.NewGuid(),
            Name = "default",
            IsDefault = true,
            HeaderHtml = DefaultMailHeaderHtml,
            FooterHtml = DefaultMailFooterHtml,
        };
        _context.MailLayouts.Add(layout);

        _context.MailTemplates.Add(new MailTemplate
        {
            Id = Guid.NewGuid(),
            Name = "default",
            Kind = MailTemplateKind.Mailing,
            SubjectTemplate = "Nieuws van Gyas",
            BodyMarkdown = DefaultMailBodyMarkdown,
            DefaultLayoutId = layout.Id,
        });

        return layout.Id;
    }

    private const string DefaultMailHeaderHtml = """
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:#ffffff;border-bottom:3px solid #ed8b00;">
          <tr>
            <td style="padding:24px 32px;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:600px;margin:0 auto;">
                <tr>
                  <td>
                    <img src="http://localhost:5175/images/logo/crop/Logo_Gyas_Totaal.svg" alt="Gyas" height="40" style="display:block;height:40px;width:auto;border:0;">
                  </td>
                </tr>
              </table>
            </td>
          </tr>
        </table>
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:#ffffff;">
          <tr>
            <td style="padding:32px 32px 0 32px;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:600px;margin:0 auto;font-family:Arial,Helvetica,sans-serif;font-size:15px;line-height:1.5;color:#1f2937;">
                <tr>
                  <td>
        """;

    private const string DefaultMailFooterHtml = """
                  </td>
                </tr>
              </table>
            </td>
          </tr>
        </table>
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:#ffffff;">
          <tr>
            <td style="padding:24px 32px 32px 32px;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:600px;margin:0 auto;border-top:1px solid #e5e7eb;padding-top:16px;font-family:Arial,Helvetica,sans-serif;font-size:12px;line-height:1.6;color:#6b7280;">
                <tr>
                  <td>
                    {{AddressBlock}}
                    <br><br>
                    Je ontvangt deze e-mail omdat je lid bent van Gyas.
                  </td>
                </tr>
              </table>
            </td>
          </tr>
        </table>
        """;

    private const string DefaultMailBodyMarkdown = """
        Beste {{FirstName}},

        We hopen dat je een goede start van het seizoen hebt gehad! Hierbij een korte update over wat er de komende tijd bij de vereniging te doen is.

        **Aankomende activiteiten**

        - De zaterdagtrainingen zijn weer begonnen — check het rooster op de site voor jouw groep.
        - De algemene ledenvergadering staat gepland voor later deze maand; details volgen in een aparte mailing.
        - Aanmeldingen voor nieuwe leden voor het najaarsseizoen zijn geopend — vertel het gerust door aan vrienden en familie.

        **Een reminder**

        Zorg dat je contactgegevens up-to-date zijn in je profiel, zodat we je kunnen bereiken over boekingen, afmeldingen en clubnieuws.

        Heb je vragen? Antwoord gewoon op deze e-mail — we helpen je graag verder.

        Tot op het water,
        Het bestuur

        ---

        *Dit bericht is verstuurd naar {{Email}}. Het bij ons bekende adres:*
        {{AddressBlock}}
        """;

    private void CreateSignups(Faker faker, BlueUser adminUser, List<BlueUser> memberUsers, MemberCluster alleLedenCluster)
    {
        var today = DateTime.UtcNow;

        var activiteitenCategory = _context.SignupCategories.Add(new SignupCategory
        {
            Id = Guid.NewGuid(),
            Title = "Activiteiten",
            SortOrder = 1,
        }).Entity;

        var sollicitatiesCategory = _context.SignupCategories.Add(new SignupCategory
        {
            Id = Guid.NewGuid(),
            Title = "Sollicitaties",
            SortOrder = 2,
        }).Entity;

        var overigCategory = _context.SignupCategories.Add(new SignupCategory
        {
            Id = Guid.NewGuid(),
            Title = "Overig",
            SortOrder = 3,
        }).Entity;

        // Open dag — simple signup with a meal-choice radio list
        var mealFieldId = Guid.NewGuid();
        var openDag = new Domain.Models.Signup.Signup
        {
            Id = Guid.NewGuid(),
            Title = "Open dag",
            Description = "Schrijf je in voor de open dag van de vereniging.",
            CategoryId = activiteitenCategory.Id,
            EndDate = today.AddDays(5),
            AllowMultiple = false,
            AllowDelete = true,
            AllowUpdate = true,
            MaxSignups = 40,
            HideSignups = false,
            Anonymous = false,
            InputFields = new List<SignupInputField>
            {
                new()
                {
                    Id = mealFieldId,
                    Title = "Maaltijdkeuze",
                    Note = "We verzorgen een eenvoudige lunch na afloop.",
                    Type = SignupInputFieldType.RadioList,
                    Options = "Vegetarisch,Vlees,Vis",
                    Visible = true,
                    SortOrder = 1,
                },
            },
        };

        // Trainingsweekend — signup with a text field and a checkbox
        var trainingsweekend = new Domain.Models.Signup.Signup
        {
            Id = Guid.NewGuid(),
            Title = "Trainingsweekend Friesland",
            Description = "Jaarlijks meerdaags trainingskamp. Geef je op voor het volledige weekend.",
            CategoryId = activiteitenCategory.Id,
            EndDate = today.AddDays(14),
            AllowMultiple = false,
            AllowDelete = true,
            AllowUpdate = true,
            MaxSignups = 24,
            MaxWaitlist = 8,
            HideSignups = false,
            Anonymous = false,
            InputFields = new List<SignupInputField>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Title = "Bijzonderheden / dieetwensen",
                    Type = SignupInputFieldType.Textarea,
                    Visible = true,
                    SortOrder = 1,
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    Title = "Ik heb een auto en kan meerijders meenemen",
                    Type = SignupInputFieldType.Checkbox,
                    Visible = true,
                    SortOrder = 2,
                },
            },
        };

        // Bestuurslid gezocht — sollicitatie signup
        var motivatieFieldId = Guid.NewGuid();
        var bestuurslid = new Domain.Models.Signup.Signup
        {
            Id = Guid.NewGuid(),
            Title = "Bestuurslid gezocht: penningmeester",
            Description = "Ben jij financieel onderlegd en wil je de vereniging helpen? Solliciteer hier.",
            CategoryId = sollicitatiesCategory.Id,
            EndDate = today.AddDays(21),
            AllowMultiple = false,
            AllowDelete = true,
            AllowUpdate = true,
            HideSignups = true,
            Anonymous = false,
            InputFields = new List<SignupInputField>
            {
                new()
                {
                    Id = motivatieFieldId,
                    Title = "Motivatie",
                    Note = "Leg kort uit waarom je je kandidaat stelt.",
                    Type = SignupInputFieldType.Textarea,
                    Visible = false,
                    SortOrder = 1,
                },
            },
        };

        // Materiaalcommissie — overig signup, no extra fields
        var materiaalcommissie = new Domain.Models.Signup.Signup
        {
            Id = Guid.NewGuid(),
            Title = "Materiaalcommissie onderhoudsochtend",
            Description = "Help mee met het seizoensonderhoud van de boten op zaterdag 12 juli.",
            CategoryId = overigCategory.Id,
            EndDate = today.AddDays(10),
            AllowMultiple = false,
            AllowDelete = true,
            AllowUpdate = false,
            MaxSignups = 12,
            HideSignups = false,
            Anonymous = false,
        };

        _context.Signups.AddRange(openDag, trainingsweekend, bestuurslid, materiaalcommissie);

        foreach (var signup in new[] { openDag, trainingsweekend, bestuurslid, materiaalcommissie })
            signup.Clusters.Add(new SignupCluster { MemberClusterId = alleLedenCluster.Id });

        var mealOptions = new[] { "Vegetarisch", "Vlees", "Vis" };

        // 8 random members sign up for open dag
        foreach (var user in faker.Random.ListItems(memberUsers, Math.Min(8, memberUsers.Count)))
        {
            openDag.Responses.Add(new SignupResponse
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                FieldValues = new List<SignupResponseFieldValue>
                {
                    new() { Id = Guid.NewGuid(), FieldId = mealFieldId, Value = faker.PickRandom(mealOptions) },
                },
            });
        }

        // 5 random members sign up for trainingsweekend
        foreach (var user in faker.Random.ListItems(memberUsers, Math.Min(5, memberUsers.Count)))
        {
            trainingsweekend.Responses.Add(new SignupResponse
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                FieldValues = new List<SignupResponseFieldValue>(),
            });
        }

        // 2 members apply for bestuurslid
        foreach (var user in faker.Random.ListItems(memberUsers, Math.Min(2, memberUsers.Count)))
        {
            bestuurslid.Responses.Add(new SignupResponse
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                FieldValues = new List<SignupResponseFieldValue>
                {
                    new() { Id = Guid.NewGuid(), FieldId = motivatieFieldId, Value = "Ik wil graag een bijdrage leveren aan de vereniging." },
                },
            });
        }

        // 4 members sign up for materiaalcommissie
        foreach (var user in faker.Random.ListItems(memberUsers, Math.Min(4, memberUsers.Count)))
        {
            materiaalcommissie.Responses.Add(new SignupResponse
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                FieldValues = new List<SignupResponseFieldValue>(),
            });
        }
    }

    private async Task<NewsPost> CreateNewsAsync()
    {
        var gyasIcon  = await CreateNewsIconAsync("Gyas", "gyas-logo.png");
        var flagIcon  = await CreateNewsIconAsync("Vlag", "flag.png");
        var bowaIcon  = await CreateNewsIconAsync("Bowa", "bowa.png");

        var openDayPost = new NewsPost
        {
            Id = Guid.NewGuid(),
            Title = "Open dag: kom roeien bij Gyas",
            ShortText = "Nieuw in Groningen of altijd al willen roeien? Op onze open dag laten we je kennismaken met de boot, de loods en de club. Ervaren roeiers en bestuursleden staan de hele dag klaar om je rond te leiden, vragen te beantwoorden en je een eerste keer mee het water op te nemen.\n\nOok als je nog niet zeker weet of roeien iets voor je is, is dit de perfecte gelegenheid om de sfeer te proeven. We sluiten de dag af met een gezamenlijke borrel in de loods, waar je kennis kunt maken met andere (aspirant-)leden.",
            AdditionalText = "Iedereen is welkom, ervaring is niet nodig. Loop binnen tussen 10:00 en 16:00 uur, dan staat er een boot voor je klaar en is er koffie en thee in de loods.",
            MembersOnly = false,
            IconId = gyasIcon.Id,
        };

        _context.NewsPosts.AddRange(
            openDayPost,
            new NewsPost
            {
                Id = Guid.NewGuid(),
                Title = "Vlag uit voor de Varsity",
                ShortText = "Onze eerste acht heeft de Varsity gewonnen! Een prachtige prestatie na een seizoen vol hard trainen, vroege ochtenden op het water en wedstrijden in binnen- en buitenland. De ploeg heeft het hele jaar toegewerkt naar dit moment en dat heeft zich dubbel en dwars uitbetaald.\n\nNamens het bestuur en alle leden: heel veel felicitaties aan de roeiers, de stuurman en de coaches die hier dag in dag uit aan hebben bijgedragen. De vlag hangt vanaf vandaag trots bij de loods.",
                AdditionalText = "De wedstrijd werd verroeid op de Bosbaan, waar onze ploeg een ruime voorsprong nam in de laatste 500 meter. Felicitaties aan iedereen die heeft bijgedragen aan dit resultaat.",
                MembersOnly = false,
                IconId = flagIcon.Id,
            },
            new NewsPost
            {
                Id = Guid.NewGuid(),
                Title = "Nieuwe samenwerking met Bowa",
                ShortText = "Gyas en Bowa slaan de handen ineen voor onderhoud aan de botenloods en materiaal. Bowa brengt jarenlange ervaring mee op het gebied van onderhoud en renovatie, en gaat ons helpen om de loods en onze vloot in topconditie te houden.\n\nDe samenwerking is voor meerdere seizoenen aangegaan en omvat onder andere periodiek onderhoud aan de boten, kleine reparaties en advies bij toekomstige verbouwingen aan de loods.",
                AdditionalText = "Dankzij deze samenwerking kunnen we onze boten en loods het komende seizoen op niveau houden. Meer details volgen tijdens de eerstvolgende ledenvergadering.",
                MembersOnly = false,
                IconId = bowaIcon.Id,
            },
            new NewsPost
            {
                Id = Guid.NewGuid(),
                Title = "Agenda algemene ledenvergadering",
                ShortText = "De agenda voor de komende ALV staat online. Leden kunnen deze inzien in het ledenportaal en worden van harte uitgenodigd om aanwezig te zijn en hun stem te laten horen over de plannen voor het komende seizoen.\n\nMocht je zelf een onderwerp willen agenderen, dan kan dat tot een week voor de vergadering via het bestuur. Inloop is vanaf 19:30 uur met koffie en thee, de vergadering start om 20:00 uur.",
                AdditionalText = "Onderwerpen op de agenda zijn onder andere de begroting voor het nieuwe seizoen en de verkiezing van twee nieuwe bestuursleden.",
                MembersOnly = true,
                IconId = gyasIcon.Id,
            }
        );

        return openDayPost;
    }

    // Pins the open day post for the next month, so a fresh dev environment shows a pinned item - and, once
    // the pin expires or is deleted in /tools/featured, the automatic carousel.
    private void CreateFeaturedPin(NewsPost post)
    {
        _context.FeaturedItems.Add(new FeaturedItem
        {
            Id = Guid.NewGuid(),
            ContentType = FeaturedContentType.NewsPost,
            ContentId = post.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            SortOrder = 0,
        });
    }

    private void CreateAgendaItems()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        _context.AgendaItems.AddRange(
            new AgendaItem
            {
                Id = Guid.NewGuid(),
                Date = today.AddDays(-30),
                Time = new TimeOnly(19, 30),
                Title = "Algemene ledenvergadering (najaar)",
                Description = "De halfjaarlijkse ALV met onder andere de begroting en een terugblik op het afgelopen seizoen.",
                EndTime = new TimeOnly(21, 30),
            },
            new AgendaItem
            {
                Id = Guid.NewGuid(),
                Date = today.AddDays(-10),
                Time = new TimeOnly(9, 0),
                Title = "Onderhoudsochtend botenloods",
                Description = "Samen met Bowa de boten en de loods klaarmaken voor het nieuwe seizoen.",
                EndTime = new TimeOnly(13, 0),
            },
            new AgendaItem
            {
                Id = Guid.NewGuid(),
                Date = today.AddDays(3),
                Time = new TimeOnly(10, 0),
                Title = "Open dag: kom roeien bij Gyas",
                Description = "Kennismaken met de boot, de loods en de club. Ervaren roeiers en bestuursleden staan klaar om je rond te leiden.",
                EndTime = new TimeOnly(16, 0),
            },
            new AgendaItem
            {
                Id = Guid.NewGuid(),
                Date = today.AddDays(7),
                Title = "Clubkampioenschappen",
                Description = "Het hele weekend wedstrijden tussen de eigen ploegen, afgesloten met een feestavond in de loods.",
                EndDate = today.AddDays(8),
            },
            new AgendaItem
            {
                Id = Guid.NewGuid(),
                Date = today.AddDays(21),
                Time = new TimeOnly(19, 30),
                Title = "Algemene ledenvergadering (voorjaar)",
                Description = "Verkiezing van twee nieuwe bestuursleden en een vooruitblik op het komende seizoen.",
                EndTime = new TimeOnly(21, 30),
            }
        );
    }

    private async Task<byte[]> CreateGalleryWatermarkAsync()
    {
        const string fileName = "watermark.png";
        var bytes = LoadSeedImage(fileName);
        var stored = await _fileStorageService.StoreAsync(FileCategory.Branding, new MemoryStream(bytes), fileName, "image/png");
        _context.AppSettings.Local.Single().GalleryWatermarkFileId = stored.Id;
        return bytes;
    }

    // Photos are processed inline rather than via the Hangfire PhotoProcessingJob: that job lives in Core
    // (unreachable from Infra) and Hangfire may not be running yet, which would leave the album stuck in
    // Processing. Uses the same seeded watermark the job would read from AppSettings.
    private async Task<List<Photo>> CreateSunsetAlbumAsync(byte[] watermark)
    {
        var album = _context.PhotoAlbums.Add(new PhotoAlbum
        {
            Id = Guid.NewGuid(),
            Title = "Sunset",
            IsPublished = true,
            IsPublic = true,
        }).Entity;

        var shotAt = DateTime.UtcNow.Date.AddDays(-14).AddHours(19);
        var files = Directory.GetFiles(SeedPhotosPath, "*.png").Order(StringComparer.Ordinal).ToList();
        var photos = new List<Photo>();

        foreach (var (path, index) in files.Select((path, index) => (path, index)))
        {
            var fileName = Path.GetFileName(path);
            var bytes = await File.ReadAllBytesAsync(path);
            var processed = _imageProcessingService.Process(new MemoryStream(bytes), new MemoryStream(watermark));

            var photoId = Guid.NewGuid();
            var original = await _fileStorageService.StoreAsync(FileCategory.PhotosFull, new MemoryStream(bytes), fileName, "image/png");
            var display = await _fileStorageService.StoreAsync(FileCategory.PhotosDisplay, new MemoryStream(processed.Display), $"{photoId}-display.jpg", "image/jpeg");
            var thumbnail = await _fileStorageService.StoreAsync(FileCategory.PhotosThumbnails, new MemoryStream(processed.Thumbnail), $"{photoId}-thumb.jpg", "image/jpeg");

            photos.Add(_context.Photos.Add(new Photo
            {
                Id = photoId,
                AlbumId = album.Id,
                OriginalFileId = original.Id,
                DisplayFileId = display.Id,
                ThumbnailFileId = thumbnail.Id,
                Status = PhotoStatus.Ready,
                TakenAt = processed.TakenAt ?? shotAt.AddMinutes(index * 7),
            }).Entity);
        }

        return photos;
    }

    // Covers every state the moderation screens handle: pending items for the queue, approved and rejected
    // history, a rejected tag next to a fresh pending re-proposal for the same member, and a photo with an
    // approved title plus a newer pending one (approving it should reject the old title).
    // Runs after the main save: auditing stamps CreatedByUserId (the submitter) with the acting user, which is
    // nobody while seeding, so the submitter and submission time are set afterwards with ExecuteUpdate,
    // which bypasses the change tracker and therefore the audit stamping.
    private async Task CreatePhotoModerationAsync(List<Photo> photos, BlueUser reviewer, List<BlueUser> members)
    {
        if (photos.Count < 4 || members.Count < 10)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var submissions = new List<(object Entity, Guid SubmitterId, DateTime SubmittedAt)>();

        PhotoTag Tag(Photo photo, BlueUser tagged, BlueUser submitter, ModerationStatus status, int daysAgo)
        {
            var tag = _context.PhotoTags.Add(new PhotoTag
            {
                Id = Guid.NewGuid(),
                PhotoId = photo.Id,
                UserId = tagged.Id,
                Status = status,
                ReviewedAt = status == ModerationStatus.Pending ? null : now.AddDays(-daysAgo + 1),
                ReviewedByUserId = status == ModerationStatus.Pending ? null : reviewer.Id,
            }).Entity;
            submissions.Add((tag, submitter.Id, now.AddDays(-daysAgo)));
            return tag;
        }

        PhotoTitle Title(Photo photo, string text, BlueUser submitter, ModerationStatus status, int daysAgo)
        {
            var title = _context.PhotoTitles.Add(new PhotoTitle
            {
                Id = Guid.NewGuid(),
                PhotoId = photo.Id,
                Text = text,
                Status = status,
                ReviewedAt = status == ModerationStatus.Pending ? null : now.AddDays(-daysAgo + 1),
                ReviewedByUserId = status == ModerationStatus.Pending ? null : reviewer.Id,
            }).Entity;
            submissions.Add((title, submitter.Id, now.AddDays(-daysAgo)));
            return title;
        }

        // Photo 1: fully moderated, plus one pending tag.
        Title(photos[0], "Gouden uur op het water", members[0], ModerationStatus.Approved, 12);
        Tag(photos[0], members[1], members[0], ModerationStatus.Approved, 12);
        Tag(photos[0], members[2], members[0], ModerationStatus.Approved, 11);
        Tag(photos[0], members[3], members[1], ModerationStatus.Pending, 2);

        // Photo 2: approved title with a newer pending replacement; rejected tag re-proposed.
        Title(photos[1], "Laatste rondje voor zonsondergang", members[4], ModerationStatus.Approved, 10);
        Title(photos[1], "Uitroeien in de avondzon", members[5], ModerationStatus.Pending, 1);
        Tag(photos[1], members[6], members[4], ModerationStatus.Rejected, 9);
        Tag(photos[1], members[6], members[5], ModerationStatus.Pending, 1);

        // Photo 3: only pending proposals.
        Title(photos[2], "Stilte op het Reitdiep", members[7], ModerationStatus.Pending, 3);
        Tag(photos[2], members[8], members[7], ModerationStatus.Pending, 3);

        // Photo 4: a rejected title and nothing approved.
        Title(photos[3], "asdf", members[9], ModerationStatus.Rejected, 8);

        await _context.SaveChangesAsync();

        foreach (var (entity, submitterId, submittedAt) in submissions)
        {
            if (entity is PhotoTag tag)
            {
                await _context.PhotoTags.Where(x => x.Id == tag.Id).ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.CreatedByUserId, submitterId)
                    .SetProperty(x => x.CreatedAt, submittedAt));
            }
            else if (entity is PhotoTitle title)
            {
                await _context.PhotoTitles.Where(x => x.Id == title.Id).ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.CreatedByUserId, submitterId)
                    .SetProperty(x => x.CreatedAt, submittedAt));
            }
        }
    }

    private async Task<NewsIcon> CreateNewsIconAsync(string name, string fileName)
    {
        using var content = new MemoryStream(LoadSeedImage(fileName));
        var storedFile = await _fileStorageService.StoreAsync(FileCategory.Icons, content, fileName, "image/png");
        var icon = new NewsIcon { Id = Guid.NewGuid(), Name = name, FileId = storedFile.Id };
        _context.NewsIcons.Add(icon);
        return icon;
    }

    // Meets the default ASP.NET Core Identity password policy (min 6 chars, upper, lower,
    // digit, and non-alphanumeric) regardless of environment-specific relaxations.
    private static string GenerateSecurePassword()
    {
        const string uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lowercase = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string special = "!@#$%^&*-_=+";
        const string all = uppercase + lowercase + digits + special;

        var chars = new List<char>
        {
            uppercase[RandomNumberGenerator.GetInt32(uppercase.Length)],
            lowercase[RandomNumberGenerator.GetInt32(lowercase.Length)],
            digits[RandomNumberGenerator.GetInt32(digits.Length)],
            special[RandomNumberGenerator.GetInt32(special.Length)],
        };

        for (var i = chars.Count; i < 16; i++)
            chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);

        // Fisher-Yates shuffle so the required-class characters aren't always in the first positions.
        for (var i = chars.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars.ToArray());
    }

    private static byte[] LoadSeedImage(string fileName) =>
        File.ReadAllBytes(Path.Combine(SeedImagesPath, fileName));

    private static void VerifyResult(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new Exception(result.Errors.First().Description);
    }
}
