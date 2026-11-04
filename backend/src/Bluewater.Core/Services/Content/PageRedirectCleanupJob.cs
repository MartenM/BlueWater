using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Content;

/// <summary>Recurring job deleting expired page redirects (they're already ignored once expired).</summary>
public class PageRedirectCleanupJob
{
    public const string RecurringJobId = "page-redirect-cleanup";

    private readonly BluewaterContext _db;

    public PageRedirectCleanupJob(BluewaterContext db)
    {
        _db = db;
    }

    public Task<int> ExecuteAsync()
    {
        var now = DateTime.UtcNow;
        return _db.PageRedirects.Where(r => r.ExpiresAt <= now).ExecuteDeleteAsync();
    }
}
