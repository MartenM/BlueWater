using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Context;
using Bluewater.Infra.Options;
using Bluewater.Infra.Services.Abstractions;
using Bluewater.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bluewater.Tests.Context;

public class BluewaterContextSeederTests : SqliteServiceTestBase
{
    [Fact]
    public async Task SeedDevelopmentAsync_UsesAdminPassword_WhenNotConfigured()
    {
        await GetService<BluewaterContextSeeder>().SeedDevelopmentAsync();

        var admin = await Db.Users.FirstAsync(x => x.UserName == "admin");
        (await UserManager.CheckPasswordAsync(admin, "admin")).ShouldBeTrue();
    }

    [Fact]
    public async Task SeedDevelopmentAsync_UsesConfiguredAdminPassword()
    {
        GetService<IOptions<SeedingOptions>>().Value.AdminPassword = "Configured1!";

        await GetService<BluewaterContextSeeder>().SeedDevelopmentAsync();

        var admin = await Db.Users.FirstAsync(x => x.UserName == "admin");
        (await UserManager.CheckPasswordAsync(admin, "Configured1!")).ShouldBeTrue();
        (await UserManager.CheckPasswordAsync(admin, "admin")).ShouldBeFalse();
    }

    [Fact]
    public async Task SeedAsync_AssignsPlaceholderProfilePicture_ToAdminUser()
    {
        var seeder = GetService<BluewaterContextSeeder>();

        await seeder.SeedDevelopmentAsync();

        var admin = await Db.Users.FirstAsync(x => x.UserName == "admin");
        admin.ProfilePictureFileId.ShouldNotBeNull();

        var fileStorageService = GetService<IFileStorageService>();
        var (metadata, content) = await fileStorageService.RetrieveAsync(admin.ProfilePictureFileId!.Value);
        await using var _ = content;
        metadata.ContentType.ShouldBe("image/png");

        using var buffered = new MemoryStream();
        await content.CopyToAsync(buffered);
        var bytes = buffered.ToArray();

        var pngSignature = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        bytes.AsSpan(0, 8).SequenceEqual(pngSignature).ShouldBeTrue();

        var width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        var height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
        width.ShouldBe(75);
        height.ShouldBe(100);
    }

    [Fact]
    public async Task SeedDevelopmentAsync_SeedsSunsetAlbum_WithProcessedPhotos()
    {
        await GetService<BluewaterContextSeeder>().SeedDevelopmentAsync();

        var album = await Db.PhotoAlbums.Include(x => x.Photos).SingleAsync(x => x.Title == "Sunset");
        album.IsPublished.ShouldBeTrue();
        album.Photos.Count.ShouldBe(4);

        var watermarkFileId = (await Db.AppSettings.SingleAsync()).GalleryWatermarkFileId;
        watermarkFileId.ShouldNotBeNull();
        var (watermarkMetadata, watermarkContent) = await GetService<IFileStorageService>().RetrieveAsync(watermarkFileId.Value);
        await watermarkContent.DisposeAsync();
        watermarkMetadata.ContentType.ShouldBe("image/png");

        var fileStorageService = GetService<IFileStorageService>();
        foreach (var photo in album.Photos)
        {
            photo.Status.ShouldBe(PhotoStatus.Ready);
            photo.TakenAt.ShouldNotBeNull();

            var (metadata, content) = await fileStorageService.RetrieveAsync(photo.ThumbnailFileId!.Value);
            await content.DisposeAsync();
            metadata.ContentType.ShouldBe("image/jpeg");
            (await fileStorageService.RetrieveAsync(photo.DisplayFileId!.Value)).Content.Dispose();
            (await fileStorageService.RetrieveAsync(photo.OriginalFileId)).Content.Dispose();
        }
    }

    [Fact]
    public async Task SeedDevelopmentAsync_SeedsPhotoModeration_WithRealSubmittersAndReviewers()
    {
        await GetService<BluewaterContextSeeder>().SeedDevelopmentAsync();

        var userIds = await Db.Users.Select(x => x.Id).ToListAsync();
        var tags = await Db.PhotoTags.AsNoTracking().ToListAsync();
        var titles = await Db.PhotoTitles.AsNoTracking().ToListAsync();

        tags.Select(x => x.Status).Distinct().Count().ShouldBe(3);
        titles.Select(x => x.Status).Distinct().Count().ShouldBe(3);

        foreach (var (createdBy, status, reviewedBy) in tags.Select(x => (x.CreatedByUserId, x.Status, x.ReviewedByUserId))
                     .Concat(titles.Select(x => (x.CreatedByUserId, x.Status, x.ReviewedByUserId))))
        {
            userIds.ShouldContain(createdBy);
            if (status == ModerationStatus.Pending)
                reviewedBy.ShouldBeNull();
            else
                userIds.ShouldContain(reviewedBy!.Value);
        }

        // A rejected tag and a fresh pending re-proposal for the same member on the same photo.
        tags.GroupBy(x => (x.PhotoId, x.UserId))
            .ShouldContain(g => g.Any(t => t.Status == ModerationStatus.Rejected) && g.Any(t => t.Status == ModerationStatus.Pending));
    }

    [Fact]
    public async Task SeedAsync_CreatesDefaultMailLayoutAndTemplate()
    {
        var seeder = GetService<BluewaterContextSeeder>();

        await seeder.SeedDevelopmentAsync();

        var layout = await Db.MailLayouts.SingleAsync(x => x.Name == "default");
        layout.IsDefault.ShouldBeTrue();
        layout.HeaderHtml.ShouldContain("Logo_Gyas_Totaal.svg");
        layout.FooterHtml.ShouldContain("{{AddressBlock}}");

        var template = await Db.MailTemplates.SingleAsync(x => x.Name == "default");
        template.Kind.ShouldBe(Domain.Models.Mail.MailTemplateKind.Mailing);
        template.DefaultLayoutId.ShouldBe(layout.Id);
        template.BodyMarkdown.ShouldContain("{{FirstName}}");
    }

    [Fact]
    public async Task SeedAsync_CreatesRequiredTransactionalMailTemplates()
    {
        var seeder = GetService<BluewaterContextSeeder>();

        await seeder.SeedDevelopmentAsync();

        var welcome = await Db.MailTemplates.SingleAsync(
            x => x.Name == Domain.Models.Mail.TransactionalMailTemplateNames.WelcomeEmail);
        welcome.Kind.ShouldBe(Domain.Models.Mail.MailTemplateKind.Transactional);

        var defaultLayout = await Db.MailLayouts.SingleAsync(x => x.Name == "default");
        welcome.DefaultLayoutId.ShouldBe(defaultLayout.Id);
    }

    [Fact]
    public async Task SeedAsync_DoesNotDuplicate_RequiredTransactionalMailTemplates_OnSubsequentStartup()
    {
        var seeder = GetService<BluewaterContextSeeder>();
        await seeder.SeedDevelopmentAsync();

        // Simulate a re-run against an existing DB (the "Users already exist" path).
        await seeder.SeedDevelopmentAsync();

        var count = await Db.MailTemplates.CountAsync(
            x => x.Name == Domain.Models.Mail.TransactionalMailTemplateNames.WelcomeEmail);
        count.ShouldBe(1);
    }

    [Fact]
    public async Task SeedAsync_DoesNotOverwrite_ManuallyEditedTransactionalTemplateContent()
    {
        var seeder = GetService<BluewaterContextSeeder>();
        await seeder.SeedDevelopmentAsync();

        var welcome = await Db.MailTemplates.SingleAsync(
            x => x.Name == Domain.Models.Mail.TransactionalMailTemplateNames.WelcomeEmail);
        welcome.SubjectTemplate = "Admin-edited subject";
        await Db.SaveChangesAsync();

        await seeder.SeedDevelopmentAsync();

        var reloaded = await Db.MailTemplates.SingleAsync(
            x => x.Name == Domain.Models.Mail.TransactionalMailTemplateNames.WelcomeEmail);
        reloaded.SubjectTemplate.ShouldBe("Admin-edited subject");
    }

    [Fact]
    public async Task SeedAsync_DoesNothing_WhenUsersAlreadyExist()
    {
        await CreateUserAsync();

        var seeder = GetService<BluewaterContextSeeder>();
        await seeder.SeedDevelopmentAsync();

        (await Db.Seasons.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SeedProductionAsync_CreatesMinimalEnvironment()
    {
        var seeder = GetService<BluewaterContextSeeder>();

        await seeder.SeedProductionAsync();

        var admin = await Db.Users.SingleAsync(x => x.UserName == "admin");

        var category = await Db.UserGroupCategories.SingleAsync();
        category.Name.ShouldBe("General");

        var group = await Db.UserGroups
            .Include(g => g.Permissions)
            .SingleAsync();
        group.Name.ShouldBe("Administrators");
        group.UserGroupCategoryId.ShouldBe(category.Id);
        group.Permissions.Select(p => p.Permission).ToHashSet()
            .ShouldBe(Enum.GetValues<BluePermission>().ToHashSet());

        var season = await Db.Seasons.SingleAsync();

        var instance = await Db.UserGroupInstances
            .Include(i => i.Members)
            .SingleAsync();
        instance.UserGroupId.ShouldBe(group.Id);
        instance.SeasonId.ShouldBe(season.Id);
        instance.Members.ShouldHaveSingleItem().UserId.ShouldBe(admin.Id);

        var news = await Db.NewsPosts.SingleAsync();
        news.IconId.ShouldBeNull();
    }
}
