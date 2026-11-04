using System.Text.Json.Nodes;
using Bluewater.Core.Dto.Content;
using Bluewater.Core.Exceptions;
using Bluewater.Domain.Models;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Content.Components;

/// <summary>
/// Lists the current-season members of a group (optionally only those holding one role), with
/// display name, role and whether they have a profile photo. Never exposes contact details, so it's
/// allowed on public pages.
/// Settings: <c>{ groupId: string, roleId: string|null, showPhoto: bool, showRole: bool }</c>.
/// </summary>
public class MemberListComponent : IPageComponent
{
    public const string ComponentName = "memberList";

    private readonly BluewaterContext _db;

    public MemberListComponent(BluewaterContext db)
    {
        _db = db;
    }

    public string Name => ComponentName;

    public async Task<JsonObject> NormalizeSettingsAsync(JsonObject settings)
    {
        var groupId = ReadGuid(settings, "groupId")
            ?? throw new BlueValidationException("Ledenlijst: kies een groep.");
        var roleId = ReadGuid(settings, "roleId");

        var group = await _db.UserGroups.Where(g => g.Id == groupId)
            .Select(g => new { g.UserGroupCategoryId })
            .FirstOrDefaultAsync()
            ?? throw new BlueValidationException("Ledenlijst: de gekozen groep bestaat niet.");

        if (roleId != null && !await _db.UserGroupCategoryRoles.AnyAsync(r =>
                r.Id == roleId && r.UserGroupCategoryId == group.UserGroupCategoryId))
            throw new BlueValidationException("Ledenlijst: de gekozen rol hoort niet bij de categorie van de groep.");

        return new JsonObject
        {
            ["groupId"] = groupId.ToString(),
            ["roleId"] = roleId?.ToString(),
            ["showPhoto"] = ReadBool(settings, "showPhoto") ?? true,
            ["showRole"] = ReadBool(settings, "showRole") ?? true,
        };
    }

    public async Task<PageComponentDataDto> ResolveDataAsync(JsonObject settings)
    {
        var showPhoto = ReadBool(settings, "showPhoto") ?? true;
        var showRole = ReadBool(settings, "showRole") ?? true;
        var groupId = ReadGuid(settings, "groupId");
        var roleId = ReadGuid(settings, "roleId");

        var seasonId = await _db.AppSettings.Select(s => (Guid?)s.CurrentSeasonId).FirstOrDefaultAsync();
        if (groupId == null || seasonId == null)
            return Data(showPhoto, showRole, []);

        var rows = await _db.UserGroupInstanceMembers
            .Where(m => m.UserGroupInstance.UserGroupId == groupId
                        && m.UserGroupInstance.SeasonId == seasonId
                        && (roleId == null || m.UserGroupCategoryRoleId == roleId))
            .Select(m => new
            {
                m.UserId,
                m.User.Firstname,
                m.User.SurnamePrefix,
                m.User.Surname,
                m.User.Gender,
                HasPhoto = m.User.ProfilePictureFileId != null,
                RoleSort = m.UserGroupCategoryRole != null ? (int?)m.UserGroupCategoryRole.SortOrder : null,
                RolePlural = m.UserGroupCategoryRole != null ? m.UserGroupCategoryRole.NamePlural : null,
                RoleMasculine = m.UserGroupCategoryRole != null ? m.UserGroupCategoryRole.NameMasculine : null,
                RoleFeminine = m.UserGroupCategoryRole != null ? m.UserGroupCategoryRole.NameFeminine : null,
            })
            .ToListAsync();

        var members = rows
            .OrderBy(r => r.RoleSort ?? int.MaxValue)
            .ThenBy(r => r.Firstname).ThenBy(r => r.Surname)
            .DistinctBy(r => r.UserId)
            .Select(r => new MemberListEntryDto(
                r.UserId,
                string.IsNullOrEmpty(r.SurnamePrefix) ? $"{r.Firstname} {r.Surname}" : $"{r.Firstname} {r.SurnamePrefix} {r.Surname}",
                showRole && r.RolePlural != null ? RoleName(r.Gender, r.RoleMasculine, r.RoleFeminine, r.RolePlural) : null,
                showPhoto && r.HasPhoto))
            .ToList();

        return Data(showPhoto, showRole, members);
    }

    private static PageComponentDataDto Data(bool showPhoto, bool showRole, List<MemberListEntryDto> members) =>
        new(ComponentName, new MemberListDataDto(showPhoto, showRole, members));

    private static string RoleName(BlueUserSex gender, string? masculine, string? feminine, string plural) => gender switch
    {
        BlueUserSex.Female => feminine ?? masculine ?? plural,
        _ => masculine ?? feminine ?? plural,
    };

    private static Guid? ReadGuid(JsonObject settings, string key) =>
        settings[key] is JsonValue v && v.TryGetValue<string>(out var s) && Guid.TryParse(s, out var id) ? id : null;

    private static bool? ReadBool(JsonObject settings, string key) =>
        settings[key] is JsonValue v && v.TryGetValue<bool>(out var b) ? b : null;
}
