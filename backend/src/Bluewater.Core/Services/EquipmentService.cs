using Bluewater.Core.Dto.Common;
using Bluewater.Core.Dto.Material;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Material;
using Bluewater.Infra.Context;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services;

public class EquipmentService : IEquipmentService
{
    private readonly BluewaterContext _db;
    private readonly IValidator<UpsertEquipmentRequest> _validator;

    public EquipmentService(BluewaterContext db, IValidator<UpsertEquipmentRequest> validator)
    {
        _db = db;
        _validator = validator;
    }

    public async Task<PagedResult<EquipmentDto>> ListAsync(int page, int pageSize, string? search, Guid? equipmentTypeId = null, bool withoutType = false)
    {
        var query = _db.Equipment
            .AsNoTracking()
            .Include(x => x.EquipmentType)
            .Include(x => x.Manufacturer)
            .Include(x => x.ParentEquipment)
            .Include(x => x.RequiredExamType)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Name.Contains(search));

        if (withoutType)
            query = query.Where(x => x.EquipmentTypeId == null);
        else if (equipmentTypeId is not null)
            query = query.Where(x => x.EquipmentTypeId == equipmentTypeId);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => ToDto(x))
            .ToListAsync();

        return new PagedResult<EquipmentDto>(items, page, pageSize, totalCount);
    }

    public async Task<List<EquipmentLookupDto>> LookupAsync(bool outingPlannerOnly)
    {
        var query = _db.Equipment.AsNoTracking();

        if (outingPlannerOnly)
            query = query.Where(x => x.EquipmentType != null && x.EquipmentType.ShowInOutingPlanner);

        return await query
            .OrderBy(x => x.Name)
            .Select(x => new EquipmentLookupDto(
                x.Id, x.Name,
                x.EquipmentTypeId, x.EquipmentType != null ? x.EquipmentType.Name : null,
                x.ParentEquipmentId))
            .ToListAsync();
    }

    public async Task<EquipmentDto> GetAsync(Guid id)
    {
        var equipment = await _db.Equipment
            .AsNoTracking()
            .Include(x => x.EquipmentType)
            .Include(x => x.Manufacturer)
            .Include(x => x.ParentEquipment)
            .Include(x => x.RequiredExamType)
            .Include(x => x.Children).ThenInclude(x => x.EquipmentType)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new BlueNotFoundException($"Equipment '{id}' was not found.");

        return ToDto(equipment);
    }

    public async Task<EquipmentDto> CreateAsync(UpsertEquipmentRequest request)
    {
        await _validator.ValidateAndThrowAsync(request);

        await AssertValidParentAsync(id: null, request.ParentEquipmentId);

        var equipment = new Equipment
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            EquipmentTypeId = request.EquipmentTypeId,
            ManufacturerId = request.ManufacturerId,
            ParentEquipmentId = request.ParentEquipmentId,
            RequiredExamTypeId = request.RequiredExamTypeId,
            FreelyBookable = request.FreelyBookable,
            OutOfOrder = request.OutOfOrder,
            RowersWeight = request.RowersWeight,
            RowersWeightMax = request.RowersWeightMax,
            DateBuild = request.DateBuild,
            DateBought = request.DateBought,
            DateSold = request.DateSold
        };

        _db.Equipment.Add(equipment);
        await _db.SaveChangesAsync();

        return await GetAsync(equipment.Id);
    }

    public async Task<EquipmentDto> UpdateAsync(Guid id, UpsertEquipmentRequest request)
    {
        await _validator.ValidateAndThrowAsync(request);

        var equipment = await Find(id);
        await AssertValidParentAsync(id, request.ParentEquipmentId);

        equipment.Name = request.Name;
        equipment.Description = request.Description;
        equipment.EquipmentTypeId = request.EquipmentTypeId;
        equipment.ManufacturerId = request.ManufacturerId;
        equipment.ParentEquipmentId = request.ParentEquipmentId;
        equipment.RequiredExamTypeId = request.RequiredExamTypeId;
        equipment.FreelyBookable = request.FreelyBookable;
        equipment.OutOfOrder = request.OutOfOrder;
        equipment.RowersWeight = request.RowersWeight;
        equipment.RowersWeightMax = request.RowersWeightMax;
        equipment.DateBuild = request.DateBuild;
        equipment.DateBought = request.DateBought;
        equipment.DateSold = request.DateSold;

        await _db.SaveChangesAsync();

        return await GetAsync(equipment.Id);
    }

    public async Task DeleteAsync(Guid id)
    {
        var equipment = await Find(id);

        // Deletes are soft, so the FK's Restrict never fires: detach linked equipment explicitly.
        var children = await _db.Equipment.Where(x => x.ParentEquipmentId == id).ToListAsync();
        foreach (var child in children)
            child.ParentEquipmentId = null;

        _db.Equipment.Remove(equipment);
        await _db.SaveChangesAsync();
    }

    /// <summary>Links are one level deep: a parent has no parent of its own, and a child has no children.</summary>
    private async Task AssertValidParentAsync(Guid? id, Guid? parentId)
    {
        if (parentId is null)
            return;

        if (parentId == id)
            throw new BlueValidationException("Equipment cannot be linked to itself.");

        var parent = await _db.Equipment.AsNoTracking().FirstOrDefaultAsync(x => x.Id == parentId)
            ?? throw new BlueValidationException($"Parent equipment '{parentId}' does not exist.");

        if (parent.ParentEquipmentId is not null)
            throw new BlueValidationException("The selected parent is itself linked to other equipment.");

        if (id is not null && await _db.Equipment.AnyAsync(x => x.ParentEquipmentId == id))
            throw new BlueValidationException("Equipment that has linked equipment cannot itself be linked to a parent.");
    }

    private async Task<Equipment> Find(Guid id)
    {
        return await _db.Equipment.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new BlueNotFoundException($"Equipment '{id}' was not found.");
    }

    private static EquipmentDto ToDto(Equipment x) => new(
        x.Id, x.Name, x.Description,
        x.EquipmentTypeId, x.EquipmentType?.Name,
        x.ManufacturerId, x.Manufacturer?.Name,
        x.ParentEquipmentId, x.ParentEquipment?.Name,
        x.RequiredExamTypeId, x.RequiredExamType?.Name,
        x.FreelyBookable, x.OutOfOrder,
        x.RowersWeight, x.RowersWeightMax,
        x.DateBuild, x.DateBought, x.DateSold,
        x.Children.OrderBy(c => c.Name).Select(c => new EquipmentLinkDto(c.Id, c.Name, c.EquipmentType?.Name)).ToList());
}
