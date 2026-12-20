using Bluewater.Api.Authorization;
using Bluewater.Core.Dto.Common;
using Bluewater.Core.Dto.Material;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Groups;
using Microsoft.AspNetCore.Mvc;

namespace Bluewater.Api.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class MaterialController : ControllerBase
{
    private readonly IManufacturerService _manufacturerService;
    private readonly IEquipmentTypeService _equipmentTypeService;
    private readonly IEquipmentService _equipmentService;

    public MaterialController(
        IManufacturerService manufacturerService,
        IEquipmentTypeService equipmentTypeService,
        IEquipmentService equipmentService)
    {
        _manufacturerService = manufacturerService;
        _equipmentTypeService = equipmentTypeService;
        _equipmentService = equipmentService;
    }

    // --- Equipment ---

    /// <summary>Lists equipment with optional search, type filter and pagination. withoutType returns only equipment that has no type.</summary>
    [BlueAuthorize(BluePermission.MaterialView)]
    [HttpGet]
    public Task<PagedResult<EquipmentDto>> ListEquipment(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] Guid? equipmentTypeId = null,
        [FromQuery] bool withoutType = false)
    {
        return _equipmentService.ListAsync(page, pageSize, search, equipmentTypeId, withoutType);
    }

    /// <summary>Lists all equipment in a compact, unpaged form for use in dropdowns.</summary>
    [BlueAuthorize(BluePermission.MaterialView)]
    [HttpGet("lookup")]
    public Task<List<EquipmentLookupDto>> LookupEquipment([FromQuery] bool outingPlannerOnly = false)
    {
        return _equipmentService.LookupAsync(outingPlannerOnly);
    }

    /// <summary>Gets a single piece of equipment by id.</summary>
    [BlueAuthorize(BluePermission.MaterialView)]
    [HttpGet("{id:guid}")]
    public Task<EquipmentDto> GetEquipment(Guid id)
    {
        return _equipmentService.GetAsync(id);
    }

    /// <summary>Creates a new piece of equipment.</summary>
    [BlueAuthorize(BluePermission.MaterialModify)]
    [HttpPost]
    public Task<EquipmentDto> CreateEquipment(UpsertEquipmentRequest request)
    {
        return _equipmentService.CreateAsync(request);
    }

    /// <summary>Updates a piece of equipment.</summary>
    [BlueAuthorize(BluePermission.MaterialModify)]
    [HttpPut("{id:guid}")]
    public Task<EquipmentDto> UpdateEquipment(Guid id, UpsertEquipmentRequest request)
    {
        return _equipmentService.UpdateAsync(id, request);
    }

    /// <summary>Deletes a piece of equipment.</summary>
    [BlueAuthorize(BluePermission.MaterialModify)]
    [HttpDelete("{id:guid}")]
    public Task DeleteEquipment(Guid id)
    {
        return _equipmentService.DeleteAsync(id);
    }

    // --- Equipment Types ---

    /// <summary>Lists all equipment types.</summary>
    [BlueAuthorize(BluePermission.MaterialView)]
    [HttpGet("types")]
    public Task<List<EquipmentTypeDto>> ListTypes()
    {
        return _equipmentTypeService.ListAsync();
    }

    /// <summary>Gets a single equipment type by id.</summary>
    [BlueAuthorize(BluePermission.MaterialView)]
    [HttpGet("types/{id:guid}")]
    public Task<EquipmentTypeDto> GetType(Guid id)
    {
        return _equipmentTypeService.GetAsync(id);
    }

    /// <summary>Creates a new equipment type.</summary>
    [BlueAuthorize(BluePermission.MaterialModify)]
    [HttpPost("types")]
    public Task<EquipmentTypeDto> CreateType(UpsertEquipmentTypeRequest request)
    {
        return _equipmentTypeService.CreateAsync(request);
    }

    /// <summary>Updates an equipment type.</summary>
    [BlueAuthorize(BluePermission.MaterialModify)]
    [HttpPut("types/{id:guid}")]
    public Task<EquipmentTypeDto> UpdateType(Guid id, UpsertEquipmentTypeRequest request)
    {
        return _equipmentTypeService.UpdateAsync(id, request);
    }

    /// <summary>Deletes an equipment type.</summary>
    [BlueAuthorize(BluePermission.MaterialModify)]
    [HttpDelete("types/{id:guid}")]
    public Task DeleteType(Guid id)
    {
        return _equipmentTypeService.DeleteAsync(id);
    }

    // --- Manufacturers ---

    /// <summary>Lists all manufacturers.</summary>
    [BlueAuthorize(BluePermission.MaterialView)]
    [HttpGet("manufacturers")]
    public Task<List<ManufacturerDto>> ListManufacturers()
    {
        return _manufacturerService.ListAsync();
    }

    /// <summary>Gets a single manufacturer by id.</summary>
    [BlueAuthorize(BluePermission.MaterialView)]
    [HttpGet("manufacturers/{id:guid}")]
    public Task<ManufacturerDto> GetManufacturer(Guid id)
    {
        return _manufacturerService.GetAsync(id);
    }

    /// <summary>Creates a new manufacturer.</summary>
    [BlueAuthorize(BluePermission.MaterialModify)]
    [HttpPost("manufacturers")]
    public Task<ManufacturerDto> CreateManufacturer(UpsertManufacturerRequest request)
    {
        return _manufacturerService.CreateAsync(request);
    }

    /// <summary>Updates a manufacturer.</summary>
    [BlueAuthorize(BluePermission.MaterialModify)]
    [HttpPut("manufacturers/{id:guid}")]
    public Task<ManufacturerDto> UpdateManufacturer(Guid id, UpsertManufacturerRequest request)
    {
        return _manufacturerService.UpdateAsync(id, request);
    }

    /// <summary>Deletes a manufacturer.</summary>
    [BlueAuthorize(BluePermission.MaterialModify)]
    [HttpDelete("manufacturers/{id:guid}")]
    public Task DeleteManufacturer(Guid id)
    {
        return _manufacturerService.DeleteAsync(id);
    }
}
