using System.Text.Json.Nodes;
using Bluewater.Core.Dto.Content;

namespace Bluewater.Core.Services.Content.Components;

/// <summary>
/// A built-in component that editors can place on a page as a <c>component</c> node
/// (<c>{"type":"component","attrs":{"name":…,"settings":{…}}}</c>). Register implementations as
/// <see cref="IPageComponent"/> in DI; <see cref="PageComponentRegistry"/> picks them up.
/// </summary>
public interface IPageComponent
{
    /// <summary>The node's <c>attrs.name</c>, e.g. "memberList".</summary>
    string Name { get; }

    /// <summary>Validates editor-supplied settings and returns the normalized settings to store.
    /// Throws <see cref="Exceptions.BlueValidationException"/> when invalid.</summary>
    Task<JsonObject> NormalizeSettingsAsync(JsonObject settings);

    /// <summary>Resolves render data for stored settings. Must not throw on stale settings
    /// (e.g. a deleted group) — return empty data instead.</summary>
    Task<PageComponentDataDto> ResolveDataAsync(JsonObject settings);
}
