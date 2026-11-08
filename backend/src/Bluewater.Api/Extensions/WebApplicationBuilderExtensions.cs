using System.Text;
using Amazon.S3;
using Bluewater.Api.Authorization;
using Bluewater.Api.Options;
using Bluewater.Core.Options;
using Bluewater.Core.Services;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Core.Validators;
using Bluewater.Domain.Models;
using Bluewater.Infra.Context;
using Bluewater.Infra.Options;
using Bluewater.Infra.Services;
using Bluewater.Infra.Services.Abstractions;
using FluentValidation;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TokenOptions = Bluewater.Infra.Options.TokenOptions;

namespace Bluewater.Api.Extensions;

public static class WebApplicationBuilderExtensions
{
    public static WebApplicationBuilder AddBluewater(this WebApplicationBuilder builder)
    {
        builder.Services.AddOptions<TokenOptions>()
            .Bind(builder.Configuration.GetSection("Jwt"))
            .ValidateOnStart();

        builder.Services.AddOptions<CookieAuthOptions>()
            .Bind(builder.Configuration.GetSection("Cookie"))
            .ValidateOnStart();

        builder.Services.AddOptions<DatabaseOptions>()
            .Bind(builder.Configuration.GetSection("Database"))
            .ValidateOnStart();

        builder.Services.AddOptions<CorsOptions>()
            .Bind(builder.Configuration.GetSection("Cors"))
            .ValidateOnStart();

        builder.Services.AddOptions<SeedingOptions>()
            .Bind(builder.Configuration.GetSection("Seeding"))
            .ValidateOnStart();

        builder.Services.AddOptions<MailOptions>()
            .Bind(builder.Configuration.GetSection("Mail"))
            .ValidateOnStart();

        builder.Services.AddOptions<GalleryOptions>()
            .Bind(builder.Configuration.GetSection("Gallery"))
            .ValidateOnStart();

        builder.AddFileStorage();
        builder.AddDatabase();
        builder.AddBlueCors();
        builder.AddMailAndBackgroundJobs();

        builder.Services.Configure<IdentityOptions>(options =>
        {
            // Default Lockout settings.
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            if (builder.Environment.IsDevelopment())
            {
                options.Password.RequiredLength = 4;    
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireDigit = false;
            }
        });
        
        builder.Services.AddIdentityCore<BlueUser>()
            .AddRoles<BlueRole>()
            .AddEntityFrameworkStores<BluewaterContext>()
            .AddDefaultTokenProviders();
        

        var jwtOptions = builder.Configuration.GetSection("Jwt").Get<TokenOptions>() ?? new TokenOptions();
        var cookieOptions = builder.Configuration.GetSection("Cookie").Get<CookieAuthOptions>() ?? new CookieAuthOptions();
        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.Zero
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (string.IsNullOrEmpty(context.Token) &&
                            context.Request.Cookies.TryGetValue(cookieOptions.AccessTokenCookieName, out var cookieToken) &&
                            !string.IsNullOrEmpty(cookieToken))
                        {
                            context.Token = cookieToken;
                        }
                        return Task.CompletedTask;
                    }
                };
            });
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<TokenService>();
        builder.Services.AddScoped<CurrentUserService>();
        builder.Services.AddScoped<ICurrentUserService>(sp => sp.GetRequiredService<CurrentUserService>());
        builder.Services.AddScoped<ICurrentUserAccessor>(sp => sp.GetRequiredService<CurrentUserService>());
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<ICookieAuthService, CookieAuthService>();
        builder.Services.AddScoped<IUserGroupCategoryService, UserGroupCategoryService>();
        builder.Services.AddScoped<IUserGroupCategoryRoleService, UserGroupCategoryRoleService>();
        builder.Services.AddScoped<IUserGroupService, UserGroupService>();
        builder.Services.AddScoped<IUserGroupInstanceService, UserGroupInstanceService>();
        builder.Services.AddScoped<IUserGroupMembershipService, UserGroupMembershipService>();
        builder.Services.AddScoped<IUserProfileService, UserProfileService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<INewsService, NewsService>();
        builder.Services.AddScoped<INewsIconService, NewsIconService>();
        builder.Services.AddScoped<IAgendaService, AgendaService>();
        builder.Services.AddScoped<ISeasonService, SeasonService>();
        builder.Services.AddScoped<IExamTypeService, ExamTypeService>();
        builder.Services.AddScoped<IUserExamService, UserExamService>();
        builder.Services.AddScoped<IManufacturerService, ManufacturerService>();
        builder.Services.AddScoped<IFleetEquipmentTypeService, FleetEquipmentTypeService>();
        builder.Services.AddScoped<IOarSetService, OarSetService>();
        builder.Services.AddScoped<IEquipmentService, EquipmentService>();
        builder.Services.AddScoped<IMemberClusterService, MemberClusterService>();
        builder.Services.AddScoped<ISignupCategoryService, SignupCategoryService>();
        builder.Services.AddScoped<ISignupService, SignupService>();
        builder.Services.AddScoped<IOutingService, OutingService>();
        builder.Services.AddScoped<IAvailabilityService, AvailabilityService>();
        builder.Services.AddScoped<IMaterialReservationService, MaterialReservationService>();
        builder.Services.AddScoped<IAppSettingsService, AppSettingsService>();
        builder.Services.AddScoped<IFileStorageService, FileStorageService>();
        builder.Services.AddScoped<Bluewater.Core.Services.Mail.IMergeTokenRenderer, Bluewater.Core.Services.Mail.MergeTokenRenderer>();
        builder.Services.AddScoped<Bluewater.Core.Services.Mail.IMailContentRenderer, Bluewater.Core.Services.Mail.MailContentRenderer>();
        builder.Services.AddScoped<IMailLayoutService, MailLayoutService>();
        builder.Services.AddScoped<IMailTemplateService, MailTemplateService>();
        builder.Services.AddScoped<IMailService, MailService>();
        builder.Services.AddScoped<Bluewater.Core.Services.Mail.TransactionalMailJob>();
        builder.Services.AddScoped<IMailingTargetResolverService, MailingTargetResolverService>();
        builder.Services.AddScoped<IMailingService, MailingService>();
        builder.Services.AddScoped<Bluewater.Core.Services.Mail.MailingRecipientSendJob>();
        builder.Services.AddScoped<Bluewater.Core.Services.Mail.MailProofSendJob>();
        builder.Services.AddScoped<IMailTrackingService, MailTrackingService>();
        builder.Services.AddSingleton<IImageProcessingService, ImageProcessingService>();
        builder.Services.AddScoped<Bluewater.Core.Services.Gallery.PhotoProcessingJob>();
        builder.Services.AddScoped<IGalleryAlbumService, Bluewater.Core.Services.Gallery.GalleryAlbumService>();
        builder.Services.AddScoped<IGalleryPhotoService, Bluewater.Core.Services.Gallery.GalleryPhotoService>();
        builder.Services.AddScoped<IGallerySettingsService, Bluewater.Core.Services.Gallery.GallerySettingsService>();
        builder.Services.AddScoped<IPhotoTagService, Bluewater.Core.Services.Gallery.PhotoTagService>();
        builder.Services.AddScoped<IPhotoTitleService, Bluewater.Core.Services.Gallery.PhotoTitleService>();
        builder.Services.AddScoped<IGalleryModerationService, Bluewater.Core.Services.Gallery.GalleryModerationService>();
        builder.Services.AddScoped<IUserPhotoFeedService, Bluewater.Core.Services.Gallery.UserPhotoFeedService>();
        builder.Services.AddScoped<IContentAccessService, Bluewater.Core.Services.Content.ContentAccessService>();
        builder.Services.AddScoped<INavigationService, Bluewater.Core.Services.Content.NavigationService>();
        builder.Services.AddScoped<IPageTreeService, Bluewater.Core.Services.Content.PageTreeService>();
        builder.Services.AddScoped<IPageService, Bluewater.Core.Services.Content.PageService>();
        builder.Services.AddScoped<IPageAssetService, Bluewater.Core.Services.Content.PageAssetService>();
        builder.Services.AddScoped<Bluewater.Core.Services.Content.PageContentValidator>();
        builder.Services.AddScoped<Bluewater.Core.Services.Content.Components.PageComponentRegistry>();
        builder.Services.AddScoped<Bluewater.Core.Services.Content.Components.IPageComponent, Bluewater.Core.Services.Content.Components.MemberListComponent>();
        builder.Services.AddScoped<Bluewater.Core.Services.Content.PageAssetProcessingJob>();
        builder.Services.AddScoped<Bluewater.Core.Services.Content.PageRedirectCleanupJob>();
        builder.Services.AddOptions<SignupOptions>()
            .Bind(builder.Configuration.GetSection("Signup"))
            .ValidateOnStart();
        builder.Services.AddValidatorsFromAssemblyContaining<UpsertNewsPostRequestValidator>();

        return builder;
    }

    private static void AddFileStorage(this WebApplicationBuilder builder)
    {
        var provider = builder.Configuration["FileStorage:Provider"] ?? "Local";
        switch (provider)
        {
            case "Local":
                builder.Services.AddOptions<LocalFileStorageOptions>()
                    .Bind(builder.Configuration.GetSection("FileStorage:Local"))
                    .ValidateOnStart();
                builder.Services.AddSingleton<IFileContentStore, LocalFileContentStore>();
                break;
            case "S3":
                var section = builder.Configuration.GetSection("FileStorage:S3");
                // Checked here rather than with ValidateOnStart, which only runs after the startup migrations and seeding.
                var missing = new[]
                    {
                        nameof(S3FileStorageOptions.ServiceUrl),
                        nameof(S3FileStorageOptions.Region),
                        nameof(S3FileStorageOptions.Bucket),
                        nameof(S3FileStorageOptions.AccessKey),
                        nameof(S3FileStorageOptions.SecretKey)
                    }
                    .Where(name => string.IsNullOrWhiteSpace(section[name]))
                    .ToList();
                if (missing.Count > 0)
                {
                    throw new InvalidOperationException($"FileStorage:S3 is missing required settings: {string.Join(", ", missing)}.");
                }

                builder.Services.AddOptions<S3FileStorageOptions>().Bind(section);
                builder.Services.AddSingleton<IAmazonS3>(sp =>
                    S3FileContentStore.CreateClient(sp.GetRequiredService<IOptions<S3FileStorageOptions>>().Value));
                builder.Services.AddSingleton<IFileContentStore, S3FileContentStore>();
                break;
            default:
                throw new InvalidOperationException($"Unknown FileStorage:Provider '{provider}'. Expected 'Local' or 'S3'.");
        }
    }

    private static WebApplicationBuilder AddDatabase(this WebApplicationBuilder builder)
    {
        var dbOptions = builder.Configuration.GetSection("Database").Get<DatabaseOptions>() ?? new DatabaseOptions();
        var connectionString = dbOptions.BuildConnectionString();

        builder.Services.AddDbContext<BluewaterContext>(options => options.UseNpgsql(connectionString));
        builder.Services.AddScoped<BluewaterContextSeeder>();
        builder.Services.AddScoped<ContentSeeder>();

        return builder;
    }

    private static WebApplicationBuilder AddMailAndBackgroundJobs(this WebApplicationBuilder builder)
    {
        var dbOptions = builder.Configuration.GetSection("Database").Get<DatabaseOptions>() ?? new DatabaseOptions();
        var connectionString = dbOptions.BuildConnectionString();

        builder.Services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(c => c.UseNpgsqlConnection(connectionString)));
        builder.Services.AddHangfireServer();

        // Mail jobs handle their own failure classification (bounce vs. transient) and don't
        // want Hangfire silently re-attempting a send behind their backs — a failed job should
        // surface as failed, not retry.
        GlobalJobFilters.Filters.Add(new AutomaticRetryAttribute { Attempts = 0 });

        builder.Services.AddScoped<IMailTransportService, MailTransportService>();

        return builder;
    }

    private static WebApplicationBuilder AddBlueCors(this WebApplicationBuilder builder)
    {
        var corsOptions = builder.Configuration.GetSection("Cors").Get<CorsOptions>() ?? new CorsOptions();

        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy => policy
                .WithOrigins(corsOptions.AllowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials());
        });

        return builder;
    }
}