using Bluewater.Core.Dto.Featured;
using Bluewater.Domain.Models.Featured;

namespace Bluewater.Core.Services.Featured;

/// <summary>
/// One kind of content the homepage "Uitgelicht" block can show. Each source applies that content's own
/// visibility rules for the current caller. To support a new kind: add a <see cref="FeaturedContentType"/>
/// value and an implementation, and register it as <see cref="IFeaturedContentSource"/> in both DI roots.
/// </summary>
public interface IFeaturedContentSource
{
    FeaturedContentType Type { get; }

    /// <summary>Resolves pinned content, returning only the items the caller may see.</summary>
    Task<IReadOnlyDictionary<Guid, FeaturedItemDto>> ResolveAsync(IReadOnlyCollection<Guid> ids);

    /// <summary>The latest items for the automatic carousel (shown when nothing is pinned). May be empty.</summary>
    Task<IReadOnlyList<FeaturedItemDto>> GetLatestAsync();

    /// <summary>Titles of existing content regardless of the caller's visibility, for management and validation.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetTitlesAsync(IReadOnlyCollection<Guid> ids);
}
