using Bluewater.Core.Dto.AppSettings;

namespace Bluewater.Core.Services.Abstractions;

public interface IAppSettingsService
{
    Task<MaterialPlannerSettingsDto> GetMaterialPlannerSettingsAsync();

    /// <summary>The technical site settings (/tools/settings).</summary>
    Task<SiteSettingsDto> GetAsync();

    Task<SiteSettingsDto> UpdateAsync(UpdateSiteSettingsRequest request);
}
