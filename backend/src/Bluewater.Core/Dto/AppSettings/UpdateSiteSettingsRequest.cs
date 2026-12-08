namespace Bluewater.Core.Dto.AppSettings;

public record UpdateSiteSettingsRequest(bool LoginEnabled, int MaterialPlannerStartHour, int MaterialPlannerEndHour);
