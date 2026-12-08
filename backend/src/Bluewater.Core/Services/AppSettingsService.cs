using Bluewater.Core.Dto.AppSettings;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models;
using Bluewater.Infra.Context;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services;

public class AppSettingsService : IAppSettingsService
{
    private readonly BluewaterContext _db;
    private readonly IValidator<UpdateSiteSettingsRequest> _validator;

    public AppSettingsService(BluewaterContext db, IValidator<UpdateSiteSettingsRequest> validator)
    {
        _db = db;
        _validator = validator;
    }

    public async Task<MaterialPlannerSettingsDto> GetMaterialPlannerSettingsAsync()
    {
        var settings = await _db.AppSettings.AsNoTracking().FirstAsync();
        return new MaterialPlannerSettingsDto(settings.MaterialPlannerStartHour, settings.MaterialPlannerEndHour);
    }

    public async Task<SiteSettingsDto> GetAsync()
    {
        return ToDto(await FindAsync(tracked: false));
    }

    public async Task<SiteSettingsDto> UpdateAsync(UpdateSiteSettingsRequest request)
    {
        await _validator.ValidateAndThrowAsync(request);
        var settings = await FindAsync(tracked: true);

        settings.LoginEnabled = request.LoginEnabled;
        settings.MaterialPlannerStartHour = request.MaterialPlannerStartHour;
        settings.MaterialPlannerEndHour = request.MaterialPlannerEndHour;
        await _db.SaveChangesAsync();

        return ToDto(settings);
    }

    // The settings row is created together with the first season, so it can be missing on a fresh install.
    private async Task<BlueAppSettings> FindAsync(bool tracked)
    {
        var query = tracked ? _db.AppSettings : _db.AppSettings.AsNoTracking();
        return await query.FirstOrDefaultAsync()
            ?? throw new BlueNotFoundException("The app settings have not been initialized (no current season yet).");
    }

    private static SiteSettingsDto ToDto(BlueAppSettings settings) =>
        new(settings.LoginEnabled, settings.MaterialPlannerStartHour, settings.MaterialPlannerEndHour);
}
