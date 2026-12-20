namespace Bluewater.Core.Dto.Material;

public record UpsertEquipmentRequest(
    string Name,
    string? Description,
    Guid? EquipmentTypeId,
    Guid? ManufacturerId,
    Guid? ParentEquipmentId,
    Guid? RequiredExamTypeId,
    bool FreelyBookable,
    bool OutOfOrder,
    int? RowersWeight,
    int? RowersWeightMax,
    DateOnly? DateBuild,
    DateOnly? DateBought,
    DateOnly? DateSold);
