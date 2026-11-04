using Bluewater.Core.Dto.Content;

namespace Bluewater.Core.Services.Content.Components;

/// <summary>Looks up registered <see cref="IPageComponent"/>s by name and resolves a document's component data.</summary>
public class PageComponentRegistry
{
    private readonly Dictionary<string, IPageComponent> _byName;

    public PageComponentRegistry(IEnumerable<IPageComponent> components)
    {
        _byName = components.ToDictionary(c => c.Name, StringComparer.Ordinal);
    }

    public IPageComponent? Find(string name) => _byName.GetValueOrDefault(name);

    /// <summary>Data for every component node in the document, keyed per <see cref="PageDocument"/>'s convention.</summary>
    public async Task<Dictionary<string, PageComponentDataDto>> ResolveAsync(string contentJson)
    {
        var result = new Dictionary<string, PageComponentDataDto>();
        foreach (var component in PageDocument.Components(contentJson))
        {
            var impl = Find(component.Name);
            if (impl != null)
                result[component.Key] = await impl.ResolveDataAsync(component.Settings);
        }

        return result;
    }
}
