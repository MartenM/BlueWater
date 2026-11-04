using Bluewater.Domain.Models.Groups;

namespace Bluewater.Core.Dto.Content;

/// <summary>
/// A built-in (hardcoded) frontend route that can be placed in the menu. <see cref="AnyOfPermissions"/>
/// mirrors the route's own guard; an empty list with <see cref="RequiresLogin"/> false means public.
/// </summary>
public record BuiltInRouteDto(
    string Key,
    string Path,
    string DefaultLabel,
    bool RequiresLogin,
    List<BluePermission> AnyOfPermissions);
