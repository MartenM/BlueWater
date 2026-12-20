using Bluewater.Core.Dto.Content;
using Bluewater.Domain.Models.Groups;

namespace Bluewater.Core.Services.Content;

/// <summary>A hardcoded frontend route that can be linked from the content tree / navbar.</summary>
public sealed record BuiltInRoute(
    string Key,
    string Path,
    string DefaultLabel,
    bool RequiresLogin,
    params BluePermission[] AnyOfPermissions)
{
    public BuiltInRouteDto ToDto() => new(Key, Path, DefaultLabel, RequiresLogin, AnyOfPermissions.ToList());
}

/// <summary>
/// The built-in frontend routes admins can place in the menu. Each entry's login/permission requirement
/// mirrors the guard in the corresponding SvelteKit +page.server.ts / +layout.server.ts (or, where the
/// route has no server guard, the permission its backing API requires), so the navbar can hide links a
/// caller couldn't open anyway. Keep in sync when a route's guard changes. Keys are persisted on
/// ContentNode.BuiltInRouteKey (and used by ContentSeeder), so renaming a key needs a data migration.
/// </summary>
public static class BuiltInRouteRegistry
{
    public static IReadOnlyList<BuiltInRoute> All { get; } =
    [
        new("home", "/", "Home", false),
        new("news", "/news", "Nieuws", false),
        new("agenda", "/agenda", "Agenda", false),
        new("gallery", "/gallery", "Foto's", false),
        new("signup", "/signup", "Inschrijvingen", true, BluePermission.SignupView),
        new("signup.my", "/signup/my", "Mijn inschrijvingen", true, BluePermission.SignupRespond),
        new("profile", "/profile", "Mijn profiel", true),
        new("tools.outing-planner", "/tools/outing-planner", "Outing Planner", true, BluePermission.OutingPlannerUse),
        new("tools.availability-planner", "/tools/availability-planner", "Beschikbaarheid", true, BluePermission.OutingPlannerUse),
        new("tools.material-planner", "/tools/material-planner", "Materiaalplanner", true, BluePermission.MaterialPlannerUse),
        new("tools.material", "/tools/material", "Materiaalbeheer", true, BluePermission.MaterialView),
        new("tools.users", "/tools/users", "Gebruikers", true, BluePermission.AdminUsersView),
        new("tools.groups", "/tools/groups", "Groepen", true, BluePermission.AdminViewGroups),
        new("tools.exams", "/tools/exams", "Examens", true, BluePermission.ExamsView),
        new("tools.clusters", "/tools/clusters", "Clusters", true, BluePermission.ClustersView),
        new("tools.mail", "/tools/mail", "Mail", true, BluePermission.AdminModifyMailTemplates),
        new("tools.gallery", "/tools/gallery", "Fotoalbums", true, BluePermission.GalleryManage),
        new("tools.gallery.moderation", "/tools/gallery/moderation", "Foto moderatie", true, BluePermission.GalleryModerate),
        new("tools.signup", "/tools/signup", "Inschrijvingen beheer", true, BluePermission.AdminSignupView),
        new("tools.pages", "/tools/pages", "Pagina's", true, BluePermission.PagesManage),
        new("tools.featured", "/tools/featured", "Uitgelicht", true, BluePermission.FeaturedManage),
        new("tools.settings", "/tools/settings", "Instellingen", true, BluePermission.AdminViewSettings, BluePermission.AdminModifySettings),
    ];

    private static readonly Dictionary<string, BuiltInRoute> ByKey = All.ToDictionary(r => r.Key);

    public static BuiltInRoute? Find(string? key) =>
        key != null && ByKey.TryGetValue(key, out var route) ? route : null;
}
