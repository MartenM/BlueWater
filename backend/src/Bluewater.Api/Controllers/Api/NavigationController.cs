using Bluewater.Core.Dto.Content;
using Bluewater.Core.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bluewater.Api.Controllers.Api;

/// <summary>The site navbar, built from the content tree and filtered for the caller.</summary>
[ApiController]
[Route("api/navigation")]
public class NavigationController : ControllerBase
{
    private readonly INavigationService _service;

    public NavigationController(INavigationService service)
    {
        _service = service;
    }

    /// <summary>
    /// Gets the navbar for the current caller (anonymous or logged in). Entries the caller can't open,
    /// hidden entries and groups left without children are omitted.
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    [EndpointName("GetNavigation")]
    public Task<List<NavigationItemDto>> Get()
    {
        return _service.GetMenuAsync();
    }
}
