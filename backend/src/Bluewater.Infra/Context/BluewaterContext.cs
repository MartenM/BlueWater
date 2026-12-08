using System.Linq.Expressions;
using System.Reflection;
using Bluewater.Domain.Auditing;
using Bluewater.Domain.Models;
using Bluewater.Domain.Models.Agenda;
using Bluewater.Domain.Models.Availability;
using Bluewater.Domain.Models.Auth;
using Bluewater.Domain.Models.Clusters;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Exams;
using Bluewater.Domain.Models.Featured;
using Bluewater.Domain.Models.Signup;
using Bluewater.Domain.Models.Files;
using Bluewater.Domain.Models.Fleet;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Domain.Models.MaterialPlanner;
using Bluewater.Domain.Models.Mail;
using Bluewater.Domain.Models.News;
using Bluewater.Domain.Models.Outings;
using Bluewater.Infra.Services.Abstractions;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Bluewater.Infra.Context;

public class BluewaterContext : IdentityDbContext<BlueUser, BlueRole, Guid>
{
    private readonly ICurrentUserAccessor? _currentUserAccessor;

    public BluewaterContext(DbContextOptions<BluewaterContext> options, ICurrentUserAccessor? currentUserAccessor = null)
        : base(options)
    {
        _currentUserAccessor = currentUserAccessor;
    }


    public DbSet<BlueSeason> Seasons => Set<BlueSeason>();
    public DbSet<BlueAppSettings> AppSettings => Set<BlueAppSettings>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserGroupCategory> UserGroupCategories => Set<UserGroupCategory>();
    public DbSet<UserGroup> UserGroups => Set<UserGroup>();
    public DbSet<UserGroupInstance> UserGroupInstances => Set<UserGroupInstance>();
    public DbSet<UserGroupInstanceMember> UserGroupInstanceMembers => Set<UserGroupInstanceMember>();
    public DbSet<UserGroupCategoryRole> UserGroupCategoryRoles => Set<UserGroupCategoryRole>();
    public DbSet<UserGroupPermission> UserGroupPermissions => Set<UserGroupPermission>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<NewsPost> NewsPosts => Set<NewsPost>();
    public DbSet<NewsIcon> NewsIcons => Set<NewsIcon>();
    public DbSet<AgendaItem> AgendaItems => Set<AgendaItem>();
    public DbSet<ExamType> ExamTypes => Set<ExamType>();
    public DbSet<UserExam> UserExams => Set<UserExam>();
    public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();
    public DbSet<EquipmentType> EquipmentTypes => Set<EquipmentType>();
    public DbSet<OarSet> OarSets => Set<OarSet>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<MemberCluster> MemberClusters => Set<MemberCluster>();
    public DbSet<MemberClusterCriterion> MemberClusterCriteria => Set<MemberClusterCriterion>();
    public DbSet<SignupCategory> SignupCategories => Set<SignupCategory>();
    public DbSet<Signup> Signups => Set<Signup>();
    public DbSet<SignupCluster> SignupClusters => Set<SignupCluster>();
    public DbSet<SignupInputField> SignupInputFields => Set<SignupInputField>();
    public DbSet<SignupResponse> SignupResponses => Set<SignupResponse>();
    public DbSet<SignupResponseFieldValue> SignupResponseFieldValues => Set<SignupResponseFieldValue>();
    public DbSet<Outing> Outings => Set<Outing>();
    public DbSet<OutingParticipant> OutingParticipants => Set<OutingParticipant>();
    public DbSet<OutingChangelogEntry> OutingChangelogEntries => Set<OutingChangelogEntry>();
    public DbSet<AvailabilityBlock> AvailabilityBlocks => Set<AvailabilityBlock>();
    public DbSet<MaterialReservation> MaterialReservations => Set<MaterialReservation>();
    public DbSet<MailLayout> MailLayouts => Set<MailLayout>();
    public DbSet<MailTemplate> MailTemplates => Set<MailTemplate>();
    public DbSet<Mailing> Mailings => Set<Mailing>();
    public DbSet<MailingTargetCluster> MailingTargetClusters => Set<MailingTargetCluster>();
    public DbSet<MailingTargetGroupInstance> MailingTargetGroupInstances => Set<MailingTargetGroupInstance>();
    public DbSet<MailingRecipient> MailingRecipients => Set<MailingRecipient>();
    public DbSet<MailingRecipientLink> MailingRecipientLinks => Set<MailingRecipientLink>();
    public DbSet<PhotoAlbum> PhotoAlbums => Set<PhotoAlbum>();
    public DbSet<Photo> Photos => Set<Photo>();
    public DbSet<PhotoTag> PhotoTags => Set<PhotoTag>();
    public DbSet<PhotoTitle> PhotoTitles => Set<PhotoTitle>();
    public DbSet<ContentNode> ContentNodes => Set<ContentNode>();
    public DbSet<ContentNodeViewCluster> ContentNodeViewClusters => Set<ContentNodeViewCluster>();
    public DbSet<ContentNodeEditorCluster> ContentNodeEditorClusters => Set<ContentNodeEditorCluster>();
    public DbSet<FeaturedItem> FeaturedItems => Set<FeaturedItem>();
    public DbSet<PageRevision> PageRevisions => Set<PageRevision>();
    public DbSet<PageAsset> PageAssets => Set<PageAsset>();
    public DbSet<PageRedirect> PageRedirects => Set<PageRedirect>();


    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        builder.Entity<BlueUser>(e =>
        {
            e.HasKey(x => x.Id);
            
            e.Property(x => x.Id)
                .ValueGeneratedOnAdd()
                .IsRequired();
            
            e.HasIndex(x => x.Email)
                .IsUnique();

            e.HasOne(x => x.ProfilePicture)
                .WithMany()
                .HasForeignKey(x => x.ProfilePictureFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        
        builder.Entity<RefreshToken>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasIndex(x => x.TokenHash)
                .IsUnique();

            e.HasOne<BlueUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        builder.Entity<BlueSeason>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasIndex(x => x.StartDate)
                .IsUnique();
            
            e.HasIndex(x => x.EndDate)
                .IsUnique();
        });

        builder.Entity<BlueAppSettings>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.LoginEnabled)
                .IsRequired();

            e.Property(x => x.MaterialPlannerStartHour)
                .IsRequired();

            e.Property(x => x.MaterialPlannerEndHour)
                .IsRequired();

            e.Property(x => x.CurrentSeasonId)
                .IsRequired();

            e.HasOne(x => x.CurrentSeason)
                .WithOne()
                .HasForeignKey<BlueAppSettings>(x => x.CurrentSeasonId);

            e.HasOne(x => x.GalleryWatermarkFile)
                .WithMany()
                .HasForeignKey(x => x.GalleryWatermarkFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<UserGroupCategory>(e =>
        {
            e.HasKey(x => x.Id);
        });

        builder.Entity<UserGroupCategoryRole>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne(x => x.UserGroupCategory)
                .WithMany(x => x.Roles)
                .HasForeignKey(x => x.UserGroupCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<UserGroup>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne(x => x.UserGroupCategory)
                .WithMany()
                .HasForeignKey(x => x.UserGroupCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<UserGroupInstance>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasIndex(x => new { x.UserGroupId, x.SeasonId })
                .IsUnique();

            e.HasOne(x => x.UserGroup)
                .WithMany()
                .HasForeignKey(x => x.UserGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Season)
                .WithMany()
                .HasForeignKey(x => x.SeasonId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<UserGroupInstanceMember>(e =>
        {
            e.HasKey(x => new { x.UserGroupInstanceId, x.UserId });

            e.HasOne(x => x.UserGroupInstance)
                .WithMany(x => x.Members)
                .HasForeignKey(x => x.UserGroupInstanceId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.UserGroupCategoryRole)
                .WithMany()
                .HasForeignKey(x => x.UserGroupCategoryRoleId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);
        });

        builder.Entity<UserGroupPermission>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Permission).HasConversion<string>();

            e.HasOne(x => x.UserGroup)
                .WithMany(x => x.Permissions)
                .HasForeignKey(x => x.UserGroupId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.UserGroupCategoryRole)
                .WithMany()
                .HasForeignKey(x => x.UserGroupCategoryRoleId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
        });

        builder.Entity<StoredFile>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Category).HasConversion<string>();
        });

        builder.Entity<NewsPost>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne<NewsIcon>()
                .WithMany()
                .HasForeignKey(x => x.IconId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<NewsIcon>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne<StoredFile>()
                .WithMany()
                .HasForeignKey(x => x.FileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AgendaItem>(e =>
        {
            e.HasKey(x => x.Id);
        });

        builder.Entity<ExamType>(e =>
        {
            e.HasKey(x => x.Id);
        });

        builder.Entity<UserExam>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.ExamType)
                .WithMany()
                .HasForeignKey(x => x.ExamTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Manufacturer>(e =>
        {
            e.HasKey(x => x.Id);
        });

        builder.Entity<EquipmentType>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code).IsUnique();
        });

        builder.Entity<OarSet>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne(x => x.Manufacturer)
                .WithMany()
                .HasForeignKey(x => x.ManufacturerId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
        });

        builder.Entity<Equipment>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne(x => x.EquipmentType)
                .WithMany()
                .HasForeignKey(x => x.EquipmentTypeId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            e.HasOne(x => x.Manufacturer)
                .WithMany()
                .HasForeignKey(x => x.ManufacturerId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            e.HasOne(x => x.OarSet)
                .WithMany()
                .HasForeignKey(x => x.OarSetId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            e.HasOne(x => x.RequiredExamType)
                .WithMany()
                .HasForeignKey(x => x.RequiredExamTypeId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
        });

        builder.Entity<MemberCluster>(e =>
        {
            e.HasKey(x => x.Id);
        });

        builder.Entity<MemberClusterCriterion>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasQueryFilter(x => x.MemberCluster.DeletedAt == null);

            e.Property(x => x.Type).HasConversion<string>();

            e.HasOne(x => x.MemberCluster)
                .WithMany(x => x.Criteria)
                .HasForeignKey(x => x.MemberClusterId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.UserGroupCategory)
                .WithMany()
                .HasForeignKey(x => x.UserGroupCategoryId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            e.HasOne(x => x.UserGroupCategoryRole)
                .WithMany()
                .HasForeignKey(x => x.UserGroupCategoryRoleId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            e.HasOne(x => x.UserGroup)
                .WithMany()
                .HasForeignKey(x => x.UserGroupId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
        });

        builder.Entity<SignupCategory>(e =>
        {
            e.HasKey(x => x.Id);
        });

        builder.Entity<Signup>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne(x => x.Category)
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });

        builder.Entity<SignupCluster>(e =>
        {
            e.HasKey(x => new { x.SignupId, x.MemberClusterId });

            e.HasQueryFilter(x => x.Signup.DeletedAt == null && x.MemberCluster.DeletedAt == null);

            e.HasOne(x => x.Signup)
                .WithMany(x => x.Clusters)
                .HasForeignKey(x => x.SignupId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.MemberCluster)
                .WithMany()
                .HasForeignKey(x => x.MemberClusterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SignupInputField>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Type).HasConversion<string>();

            e.HasQueryFilter(x => x.Signup.DeletedAt == null);

            e.HasOne(x => x.Signup)
                .WithMany(x => x.InputFields)
                .HasForeignKey(x => x.SignupId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SignupResponse>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasOne(x => x.Signup)
                .WithMany(x => x.Responses)
                .HasForeignKey(x => x.SignupId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SignupResponseFieldValue>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasQueryFilter(x => x.Response.DeletedAt == null);

            e.HasOne(x => x.Response)
                .WithMany(x => x.FieldValues)
                .HasForeignKey(x => x.ResponseId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Field)
                .WithMany(x => x.FieldValues)
                .HasForeignKey(x => x.FieldId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Outing>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasIndex(x => x.UserGroupInstanceId);
            e.HasIndex(x => x.OutingDate);

            e.HasOne(x => x.UserGroupInstance)
                .WithMany()
                .HasForeignKey(x => x.UserGroupInstanceId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.BoatType)
                .WithMany()
                .HasForeignKey(x => x.BoatTypeId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            e.HasOne(x => x.Boat)
                .WithMany()
                .HasForeignKey(x => x.BoatId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
        });

        builder.Entity<OutingParticipant>(e =>
        {
            e.HasKey(x => new { x.OutingId, x.UserId });

            e.Property(x => x.Role).HasConversion<string>();

            e.HasOne(x => x.Outing)
                .WithMany(x => x.Participants)
                .HasForeignKey(x => x.OutingId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AvailabilityBlock>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasIndex(x => new { x.UserId, x.Date });

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MaterialReservation>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasIndex(x => new { x.EquipmentId, x.Date });

            e.Property(x => x.CustomLabel).HasMaxLength(200);

            e.HasOne(x => x.Equipment)
                .WithMany()
                .HasForeignKey(x => x.EquipmentId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.OutingId);

            e.HasOne(x => x.Outing)
                .WithMany()
                .HasForeignKey(x => x.OutingId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
        });

        builder.Entity<OutingChangelogEntry>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasIndex(x => x.OutingId);

            e.Property(x => x.Type).HasConversion<string>();
            e.Property(x => x.Fields).HasColumnType("jsonb");

            e.HasOne(x => x.Outing)
                .WithMany(x => x.ChangelogEntries)
                .HasForeignKey(x => x.OutingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MailLayout>(e =>
        {
            e.HasKey(x => x.Id);
        });

        builder.Entity<MailTemplate>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Kind).HasConversion<string>();

            e.HasOne(x => x.DefaultLayout)
                .WithMany()
                .HasForeignKey(x => x.DefaultLayoutId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);
        });

        builder.Entity<Mailing>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Status).HasConversion<string>();

            e.HasOne(x => x.Template)
                .WithMany()
                .HasForeignKey(x => x.TemplateId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            e.HasOne(x => x.Layout)
                .WithMany()
                .HasForeignKey(x => x.LayoutId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);
        });

        builder.Entity<MailingTargetCluster>(e =>
        {
            e.HasKey(x => new { x.MailingId, x.MemberClusterId });

            e.HasQueryFilter(x => x.DeletedAt == null && x.Mailing.DeletedAt == null && x.MemberCluster.DeletedAt == null);

            e.HasOne(x => x.Mailing)
                .WithMany(x => x.TargetClusters)
                .HasForeignKey(x => x.MailingId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.MemberCluster)
                .WithMany()
                .HasForeignKey(x => x.MemberClusterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MailingTargetGroupInstance>(e =>
        {
            e.HasKey(x => new { x.MailingId, x.UserGroupInstanceId });

            e.HasQueryFilter(x => x.DeletedAt == null && x.Mailing.DeletedAt == null && x.UserGroupInstance.DeletedAt == null);

            e.HasOne(x => x.Mailing)
                .WithMany(x => x.TargetGroupInstances)
                .HasForeignKey(x => x.MailingId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.UserGroupInstance)
                .WithMany()
                .HasForeignKey(x => x.UserGroupInstanceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MailingRecipient>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasIndex(x => new { x.MailingId, x.Email }).IsUnique();
            e.HasIndex(x => x.TrackingToken).IsUnique();

            e.HasOne(x => x.Mailing)
                .WithMany(x => x.Recipients)
                .HasForeignKey(x => x.MailingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MailingRecipientLink>(e =>
        {
            e.HasKey(x => x.Id);

            e.HasIndex(x => x.Token).IsUnique();

            e.HasQueryFilter(x => x.DeletedAt == null && x.MailingRecipient.DeletedAt == null);

            e.HasOne(x => x.MailingRecipient)
                .WithMany(x => x.Links)
                .HasForeignKey(x => x.MailingRecipientId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PhotoAlbum>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            e.HasIndex(x => new { x.IsPublished, x.Date });

            e.HasOne(x => x.AgendaItem)
                .WithMany()
                .HasForeignKey(x => x.AgendaItemId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Photo>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Status).HasConversion<string>();

            e.HasIndex(x => new { x.AlbumId, x.TakenAt });

            e.HasQueryFilter(x => x.DeletedAt == null && x.Album.DeletedAt == null);

            e.HasOne(x => x.Album)
                .WithMany(x => x.Photos)
                .HasForeignKey(x => x.AlbumId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne<StoredFile>()
                .WithMany()
                .HasForeignKey(x => x.OriginalFileId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<StoredFile>()
                .WithMany()
                .HasForeignKey(x => x.DisplayFileId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<StoredFile>()
                .WithMany()
                .HasForeignKey(x => x.ThumbnailFileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PhotoTag>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Status).HasConversion<string>();

            e.HasIndex(x => new { x.PhotoId, x.Status });
            e.HasIndex(x => new { x.UserId, x.Status });

            e.HasQueryFilter(x => x.DeletedAt == null && x.Photo.DeletedAt == null && x.Photo.Album.DeletedAt == null);

            e.HasOne(x => x.Photo)
                .WithMany(x => x.Tags)
                .HasForeignKey(x => x.PhotoId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PhotoTitle>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Status).HasConversion<string>();

            e.Property(x => x.Text)
                .IsRequired()
                .HasMaxLength(200);

            e.HasIndex(x => new { x.PhotoId, x.Status });

            e.HasQueryFilter(x => x.DeletedAt == null && x.Photo.DeletedAt == null && x.Photo.Album.DeletedAt == null);

            e.HasOne(x => x.Photo)
                .WithMany(x => x.Titles)
                .HasForeignKey(x => x.PhotoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<FeaturedItem>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.ContentType).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(x => new { x.ContentType, x.ContentId });

            e.HasOne(x => x.ThumbnailFile)
                .WithMany()
                .HasForeignKey(x => x.ThumbnailFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ContentNode>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Visibility).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.MenuLabel).IsRequired().HasMaxLength(100);
            e.Property(x => x.Slug).HasMaxLength(100);
            e.Property(x => x.BuiltInRouteKey).HasMaxLength(100);
            e.Property(x => x.ExternalUrl).HasMaxLength(2000);
            e.Property(x => x.Icon).HasMaxLength(64);
            e.Property(x => x.DraftTitle).HasMaxLength(200);

            e.HasIndex(x => x.ParentId);
            e.HasIndex(x => x.ArchiveBatchId);

            e.HasOne(x => x.Parent)
                .WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ContentNodeViewCluster>(e =>
        {
            e.HasKey(x => new { x.ContentNodeId, x.MemberClusterId });

            e.HasQueryFilter(x => x.DeletedAt == null && x.ContentNode.DeletedAt == null && x.MemberCluster.DeletedAt == null);

            e.HasOne(x => x.ContentNode)
                .WithMany(x => x.ViewClusters)
                .HasForeignKey(x => x.ContentNodeId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.MemberCluster)
                .WithMany()
                .HasForeignKey(x => x.MemberClusterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ContentNodeEditorCluster>(e =>
        {
            e.HasKey(x => new { x.ContentNodeId, x.MemberClusterId });

            e.HasQueryFilter(x => x.DeletedAt == null && x.ContentNode.DeletedAt == null && x.MemberCluster.DeletedAt == null);

            e.HasOne(x => x.ContentNode)
                .WithMany(x => x.EditorClusters)
                .HasForeignKey(x => x.ContentNodeId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.MemberCluster)
                .WithMany()
                .HasForeignKey(x => x.MemberClusterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PageRevision>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.ContentJson).IsRequired();

            e.HasIndex(x => new { x.ContentNodeId, x.Number }).IsUnique();

            e.HasOne(x => x.ContentNode)
                .WithMany(x => x.Revisions)
                .HasForeignKey(x => x.ContentNodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PageAsset>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.FileName).IsRequired().HasMaxLength(255);
            e.Property(x => x.ContentType).IsRequired().HasMaxLength(100);

            e.HasIndex(x => x.ContentNodeId);

            // Assets follow their page: hidden while the owning page is archived, back on restore.
            e.HasQueryFilter(x => x.DeletedAt == null && x.ContentNode.DeletedAt == null);

            e.HasOne(x => x.ContentNode)
                .WithMany()
                .HasForeignKey(x => x.ContentNodeId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne<StoredFile>()
                .WithMany()
                .HasForeignKey(x => x.OriginalFileId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<StoredFile>()
                .WithMany()
                .HasForeignKey(x => x.DisplayFileId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<StoredFile>()
                .WithMany()
                .HasForeignKey(x => x.ThumbnailFileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PageRedirect>(e =>
        {
            e.HasKey(x => x.Id);

            e.Property(x => x.OldPath).IsRequired().HasMaxLength(1000);

            e.HasIndex(x => x.OldPath);

            e.HasOne(x => x.ContentNode)
                .WithMany()
                .HasForeignKey(x => x.ContentNodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            // Entities with an explicit filter (which must include DeletedAt itself) keep it: an unnamed
            // HasQueryFilter replaces the previous one, so applying the plain filter would drop their parent checks.
            if (typeof(IAuditable).IsAssignableFrom(entityType.ClrType) && entityType.GetDeclaredQueryFilters().Count == 0)
            {
                ApplySoftDeleteFilterMethod
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(null, [builder]);
            }
        }
    }

    private static readonly MethodInfo ApplySoftDeleteFilterMethod =
        typeof(BluewaterContext).GetMethod(nameof(ApplySoftDeleteFilter), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static void ApplySoftDeleteFilter<TEntity>(ModelBuilder builder) where TEntity : class, IAuditable
    {
        builder.Entity<TEntity>().HasQueryFilter(x => x.DeletedAt == null);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ReviveSoftDeletedRelations();
        var softDeleted = ApplyAuditing();
        var result = base.SaveChanges(acceptAllChangesOnSuccess);
        DetachSoftDeleted(softDeleted);
        return result;
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        await ReviveSoftDeletedRelationsAsync(cancellationToken);
        var softDeleted = ApplyAuditing();
        var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        DetachSoftDeleted(softDeleted);
        return result;
    }

    /// <summary>
    /// IAuditableRelation entities (composite-key join/relation rows) keep their soft-deleted row
    /// under the same key. Re-adding under that key must revive the existing row instead of
    /// inserting a duplicate, which would violate the primary key.
    /// </summary>
    private void ReviveSoftDeletedRelations()
    {
        foreach (var entry in PendingRelationAdds())
        {
            ReviveIfSoftDeletedMethod
                .MakeGenericMethod(entry.Entity.GetType())
                .Invoke(null, [this, entry]);
        }
    }

    private async Task ReviveSoftDeletedRelationsAsync(CancellationToken cancellationToken)
    {
        foreach (var entry in PendingRelationAdds())
        {
            var task = (Task)ReviveIfSoftDeletedAsyncMethod
                .MakeGenericMethod(entry.Entity.GetType())
                .Invoke(null, [this, entry, cancellationToken])!;
            await task;
        }
    }

    private List<EntityEntry<IAuditableRelation>> PendingRelationAdds() =>
        ChangeTracker.Entries<IAuditableRelation>()
            .Where(e => e.State == EntityState.Added)
            .ToList();

    private static readonly MethodInfo ReviveIfSoftDeletedMethod =
        typeof(BluewaterContext).GetMethod(nameof(ReviveIfSoftDeleted), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo ReviveIfSoftDeletedAsyncMethod =
        typeof(BluewaterContext).GetMethod(nameof(ReviveIfSoftDeletedAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static void ReviveIfSoftDeleted<TEntity>(BluewaterContext context, EntityEntry entry)
        where TEntity : class, IAuditableRelation
    {
        var predicate = BuildKeyPredicate<TEntity>(context, entry);

        // Probe without tracking: the about-to-be-inserted entity is itself tracked as Added under
        // this same key, so a tracked query would resolve identity against it instead of the real
        // (soft-deleted) persisted row.
        var probe = context.Set<TEntity>().IgnoreQueryFilters().AsNoTracking().FirstOrDefault(predicate);
        if (probe == null || probe.DeletedAt == null)
        {
            return; // genuinely new row, or already-active under this key - a real conflict, let the PK violation surface
        }

        var newValues = entry.Entity;
        entry.State = EntityState.Detached; // free the key so the real row can be loaded and tracked instead

        var existing = context.Set<TEntity>().IgnoreQueryFilters().First(predicate);
        Revive(context, existing, newValues);
    }

    private static async Task ReviveIfSoftDeletedAsync<TEntity>(BluewaterContext context, EntityEntry entry, CancellationToken cancellationToken)
        where TEntity : class, IAuditableRelation
    {
        var predicate = BuildKeyPredicate<TEntity>(context, entry);

        var probe = await context.Set<TEntity>().IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(predicate, cancellationToken);
        if (probe == null || probe.DeletedAt == null)
        {
            return;
        }

        var newValues = entry.Entity;
        entry.State = EntityState.Detached;

        var existing = await context.Set<TEntity>().IgnoreQueryFilters().FirstAsync(predicate, cancellationToken);
        Revive(context, existing, newValues);
    }

    private static void Revive<TEntity>(BluewaterContext context, TEntity existing, object newValues)
        where TEntity : class, IAuditableRelation
    {
        // CurrentValues.SetValues copies every matching scalar property by name, including
        // CreatedAt/CreatedByUserId off the brand-new (never-stamped) instance; preserve the
        // original creation audit values across the copy.
        var createdAt = existing.CreatedAt;
        var createdByUserId = existing.CreatedByUserId;

        context.Entry(existing).CurrentValues.SetValues(newValues);

        existing.CreatedAt = createdAt;
        existing.CreatedByUserId = createdByUserId;
        existing.DeletedAt = null;
        existing.DeletedByUserId = null;
    }

    private static Expression<Func<TEntity, bool>> BuildKeyPredicate<TEntity>(BluewaterContext context, EntityEntry entry)
        where TEntity : class
    {
        var keyProperties = context.Model.FindEntityType(typeof(TEntity))!.FindPrimaryKey()!.Properties;
        var parameter = Expression.Parameter(typeof(TEntity), "x");

        Expression? body = null;
        foreach (var keyProperty in keyProperties)
        {
            var currentValue = entry.Property(keyProperty.Name).CurrentValue;
            var left = Expression.Property(parameter, keyProperty.PropertyInfo!);
            var right = Expression.Constant(currentValue, keyProperty.ClrType);
            var equals = Expression.Equal(left, right);
            body = body == null ? equals : Expression.AndAlso(body, equals);
        }

        return Expression.Lambda<Func<TEntity, bool>>(body!, parameter);
    }

    private List<EntityEntry<IAuditable>> ApplyAuditing()
    {
        var userId = _currentUserAccessor?.UserId ?? Guid.Empty;
        var now = DateTime.UtcNow;
        var softDeleted = new List<EntityEntry<IAuditable>>();

        foreach (var entry in ChangeTracker.Entries<IAuditable>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedByUserId = userId;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedByUserId = userId;
                    break;
                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    entry.Entity.DeletedAt = now;
                    entry.Entity.DeletedByUserId = userId;
                    softDeleted.Add(entry);
                    break;
            }
        }

        return softDeleted;
    }

    /// <summary>
    /// Soft-deleted rows stay in the table under their original key, so leaving them tracked
    /// risks EF's navigation fixup re-attaching them to a collection navigation (e.g. via
    /// Include) on a later query in this same context, bypassing the DeletedAt query filter.
    /// Detaching forces any later read to go through a fresh, filtered query instead.
    /// </summary>
    private static void DetachSoftDeleted(List<EntityEntry<IAuditable>> softDeleted)
    {
        foreach (var entry in softDeleted)
        {
            entry.State = EntityState.Detached;
        }
    }
}