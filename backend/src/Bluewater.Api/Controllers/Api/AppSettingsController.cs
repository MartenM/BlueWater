using Bluewater.Api.Authorization;
using Bluewater.Core.Dto.AppSettings;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Groups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bluewater.Api.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class AppSettingsController : ControllerBase
{
    private readonly IAppSettingsService _appSettingsService;

    public AppSettingsController(IAppSettingsService appSettingsService)
    {
        _appSettingsService = appSettingsService;
    }

    /// <summary>Gets the global material planner timeline hour range.</summary>
    [Authorize]
    [HttpGet("material-planner")]
    public Task<MaterialPlannerSettingsDto> GetMaterialPlanner()
    {
        return _appSettingsService.GetMaterialPlannerSettingsAsync();
    }

    /// <summary>Gets the technical site settings.</summary>
    [BlueAuthorize(BluePermission.AdminViewSettings, BluePermission.AdminModifySettings)]
    [HttpGet]
    [EndpointName("GetSiteSettings")]
    public Task<SiteSettingsDto> Get()
    {
        return _appSettingsService.GetAsync();
    }

    /// <summary>Updates the technical site settings.</summary>
    [BlueAuthorize(BluePermission.AdminModifySettings)]
    [HttpPut]
    [EndpointName("UpdateSiteSettings")]
    public Task<SiteSettingsDto> Update(UpdateSiteSettingsRequest request)
    {
        return _appSettingsService.UpdateAsync(request);
    }
}
