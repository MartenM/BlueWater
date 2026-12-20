namespace Bluewater.Core.Dto.Material;

public record EquipmentTypeDto(Guid Id, string Code, string Name, bool Scull, bool Coxed, int RowersCount, bool ShowInMaterialPlanner, bool ShowInOutingPlanner);
