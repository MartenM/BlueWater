using Bluewater.Domain.Models.Files;

namespace Bluewater.Domain.Models;

public class BlueAppSettings
{
    public const int SingletonId = 1;
    
    public int Id { get; set; } = SingletonId;
    public bool LoginEnabled { get; set; } = true;

    public int MaterialPlannerStartHour { get; set; } = 6;
    public int MaterialPlannerEndHour { get; set; } = 23;

    public BlueSeason CurrentSeason { get; set; } = null!;
    public Guid CurrentSeasonId { get; set; }

    public Guid? GalleryWatermarkFileId { get; set; }
    public StoredFile? GalleryWatermarkFile { get; set; }
}