namespace Bluewater.Core.Dto.Material;

public record EquipmentLookupDto(Guid Id, string Name, Guid? EquipmentTypeId, string? EquipmentTypeName, Guid? ParentEquipmentId);
