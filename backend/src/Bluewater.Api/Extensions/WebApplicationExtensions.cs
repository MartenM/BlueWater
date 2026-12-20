using Bluewater.Core.Services.Content;
using Hangfire;
using Bluewater.Infra.Context;
using Bluewater.Infra.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bluewater.Api.Extensions;

public static class WebApplicationExtensions
{
    public static async Task<WebApplication> UseBluewater(this WebApplication app)
    {
        // Migrations
        Migrate(app);

        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<BluewaterContextSeeder>();
        var seedingOptions = scope.ServiceProvider.GetRequiredService<IOptions<SeedingOptions>>().Value;

        // Development seeding, or forced via config (e.g. for demo environments):
        var developmentSeed = app.Environment.IsDevelopment() || seedingOptions.ForceDevelopmentSeed;
        if (developmentSeed)
            await seeder.SeedDevelopmentAsync();
        else
            await seeder.SeedProductionAsync();

        // Content tree (navbar + starter pages): both environments, only while the tree is empty.
        await scope.ServiceProvider.GetRequiredService<ContentSeeder>().SeedAsync(includeExamples: developmentSeed);

        // Daily removal of expired opt-in page redirects (they're ignored once expired anyway).
        scope.ServiceProvider.GetRequiredService<IRecurringJobManager>()
            .AddOrUpdate<PageRedirectCleanupJob>(PageRedirectCleanupJob.RecurringJobId, job => job.ExecuteAsync(), Cron.Daily());

        return app;
    }

    private static void Migrate(WebApplication app)
    {
        var mainScope = app.Services.CreateScope();
        var context = mainScope.ServiceProvider.GetRequiredService<BluewaterContext>();
        
        context.Database.Migrate();
    }
}