using Bluewater.Core.Dto.Material;

namespace Bluewater.Core.Services.Abstractions;

public interface IEquipmentTypeService
{
    Task<List<EquipmentTypeDto>> ListAsync();
    Task<EquipmentTypeDto> GetAsync(Guid id);
    Task<EquipmentTypeDto> CreateAsync(UpsertEquipmentTypeRequest request);
    Task<EquipmentTypeDto> UpdateAsync(Guid id, UpsertEquipmentTypeRequest request);
    Task DeleteAsync(Guid id);
}
