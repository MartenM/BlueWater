namespace Bluewater.Core.Dto.AppSettings;

/// <summary>The technical site settings editable in /tools/settings.</summary>
public record SiteSettingsDto(bool LoginEnabled, int MaterialPlannerStartHour, int MaterialPlannerEndHour);
