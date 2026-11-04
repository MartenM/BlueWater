using Bluewater.Core.Dto.Content;

namespace Bluewater.Core.Services.Abstractions;

public interface INavigationService
{
    /// <summary>The navbar tree for the current caller, with inaccessible, hidden and empty entries removed.</summary>
    Task<List<NavigationItemDto>> GetMenuAsync();
}
