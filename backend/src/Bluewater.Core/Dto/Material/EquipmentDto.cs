namespace Bluewater.Core.Dto.Material;

public record EquipmentDto(
    Guid Id,
    string Name,
    string? Description,
    Guid? EquipmentTypeId,
    string? EquipmentTypeName,
    Guid? ManufacturerId,
    string? ManufacturerName,
    Guid? ParentEquipmentId,
    string? ParentEquipmentName,
    Guid? RequiredExamTypeId,
    string? RequiredExamTypeName,
    bool FreelyBookable,
    bool OutOfOrder,
    int? RowersWeight,
    int? RowersWeightMax,
    DateOnly? DateBuild,
    DateOnly? DateBought,
    DateOnly? DateSold,
    List<EquipmentLinkDto> Children);
