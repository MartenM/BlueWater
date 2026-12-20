using Bluewater.Core.Dto.Material;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Exams;
using Bluewater.Domain.Models.Material;
using Bluewater.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class EquipmentServiceTests : SqliteServiceTestBase
{
    private readonly IEquipmentService _sut;

    public EquipmentServiceTests()
    {
        _sut = GetService<IEquipmentService>();
    }

    [Fact]
    public async Task ListAsync_ReturnsEmpty_WhenNoEquipmentExists()
    {
        var result = await _sut.ListAsync(1, 10, null);

        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task ListAsync_FiltersByType_AndByMissingType()
    {
        CurrentUserId = (await CreateUserAsync()).Id;
        var skiff = new EquipmentType { Id = Guid.NewGuid(), Code = "1x", Name = "Skiff" };
        var oars = new EquipmentType { Id = Guid.NewGuid(), Code = "riem", Name = "Riemen" };
        Db.EquipmentTypes.AddRange(skiff, oars);
        Db.Equipment.AddRange(
            new Equipment { Id = Guid.NewGuid(), Name = "Delta", EquipmentTypeId = skiff.Id },
            new Equipment { Id = Guid.NewGuid(), Name = "Epsilon", EquipmentTypeId = skiff.Id },
            new Equipment { Id = Guid.NewGuid(), Name = "Riemen Delta", EquipmentTypeId = oars.Id },
            new Equipment { Id = Guid.NewGuid(), Name = "Trailer" });
        await Db.SaveChangesAsync();

        var byType = await _sut.ListAsync(1, 10, null, skiff.Id);
        var byTypeAndSearch = await _sut.ListAsync(1, 10, "Delta", skiff.Id);
        var untyped = await _sut.ListAsync(1, 10, null, withoutType: true);
        var all = await _sut.ListAsync(1, 10, null);

        byType.Items.Select(x => x.Name).ShouldBe(["Delta", "Epsilon"]);
        byType.TotalCount.ShouldBe(2);
        byTypeAndSearch.Items.Select(x => x.Name).ShouldBe(["Delta"]);
        untyped.Items.Select(x => x.Name).ShouldBe(["Trailer"]);
        all.TotalCount.ShouldBe(4);
    }

    [Fact]
    public async Task GetAsync_Throws_WhenEquipmentDoesNotExist()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateAsync_PersistsEquipment_WithoutRequiredExamType()
    {
        var user = await CreateUserAsync();
        CurrentUserId = user.Id;
        var request = new UpsertEquipmentRequest("Skiff", null, null, null, null, null, false, false, null, null, null, null, null);

        var result = await _sut.CreateAsync(request);

        result.Name.ShouldBe("Skiff");
        result.RequiredExamTypeId.ShouldBeNull();
        result.RequiredExamTypeName.ShouldBeNull();
        (await Db.Equipment.CountAsync(x => x.Id == result.Id)).ShouldBe(1);
    }

    [Fact]
    public async Task CreateAsync_PersistsEquipment_WithRequiredExamType()
    {
        var user = await CreateUserAsync();
        CurrentUserId = user.Id;
        var examType = await AddExamTypeAsync("Roeibewijs");
        var request = new UpsertEquipmentRequest("Vier-zonder", null, null, null, null, examType.Id, false, false, null, null, null, null, null);

        var result = await _sut.CreateAsync(request);

        result.RequiredExamTypeId.ShouldBe(examType.Id);
        result.RequiredExamTypeName.ShouldBe("Roeibewijs");
    }

    [Fact]
    public async Task UpdateAsync_ClearsRequiredExamType_WhenSetToNull()
    {
        var user = await CreateUserAsync();
        CurrentUserId = user.Id;
        var examType = await AddExamTypeAsync("Roeibewijs");
        var createRequest = new UpsertEquipmentRequest("Twee-met", null, null, null, null, examType.Id, false, false, null, null, null, null, null);
        var created = await _sut.CreateAsync(createRequest);

        var updateRequest = new UpsertEquipmentRequest("Twee-met", null, null, null, null, null, false, false, null, null, null, null, null);
        var result = await _sut.UpdateAsync(created.Id, updateRequest);

        result.RequiredExamTypeId.ShouldBeNull();
        result.RequiredExamTypeName.ShouldBeNull();
    }

    [Fact]
    public async Task UpdateAsync_Throws_WhenEquipmentDoesNotExist()
    {
        var request = new UpsertEquipmentRequest("Name", null, null, null, null, null, false, false, null, null, null, null, null);

        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.UpdateAsync(Guid.NewGuid(), request));
    }

    [Fact]
    public async Task DeleteAsync_SoftDeletesEquipment()
    {
        var user = await CreateUserAsync();
        CurrentUserId = user.Id;
        var request = new UpsertEquipmentRequest("To delete", null, null, null, null, null, false, false, null, null, null, null, null);
        var created = await _sut.CreateAsync(request);

        await _sut.DeleteAsync(created.Id);

        (await Db.Equipment.AnyAsync(x => x.Id == created.Id)).ShouldBeFalse();
        (await Db.Equipment.IgnoreQueryFilters().SingleAsync(x => x.Id == created.Id)).DeletedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_Throws_WhenEquipmentDoesNotExist()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.DeleteAsync(Guid.NewGuid()));
    }

    // -------------------------------------------------------------------------
    // Parent/child links
    // -------------------------------------------------------------------------

    [Fact]
    public async Task CreateAsync_LinksToParent_AndGetAsyncReturnsChildren()
    {
        var oarType = await AddEquipmentTypeAsync("Scullriemen", showInOutingPlanner: false);
        var boat = await _sut.CreateAsync(Request("Delta"));

        var oars = await _sut.CreateAsync(Request("Riemen Delta", parentId: boat.Id, typeId: oarType.Id));

        oars.ParentEquipmentId.ShouldBe(boat.Id);
        oars.ParentEquipmentName.ShouldBe("Delta");
        oars.Children.ShouldBeEmpty();
        (await _sut.GetAsync(boat.Id)).Children.ShouldBe([new EquipmentLinkDto(oars.Id, "Riemen Delta", "Scullriemen")]);
    }

    [Fact]
    public async Task CreateAndUpdate_Throw_WhenParentDoesNotExist()
    {
        var oars = await _sut.CreateAsync(Request("Oars"));

        await Should.ThrowAsync<BlueValidationException>(() => _sut.CreateAsync(Request("Other", parentId: Guid.NewGuid())));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.UpdateAsync(oars.Id, Request("Oars", parentId: Guid.NewGuid())));
    }

    [Fact]
    public async Task UpdateAsync_Throws_WhenParentIsItself()
    {
        var boat = await _sut.CreateAsync(Request("Delta"));

        await Should.ThrowAsync<BlueValidationException>(() => _sut.UpdateAsync(boat.Id, Request("Delta", parentId: boat.Id)));
    }

    [Fact]
    public async Task CreateAndUpdate_Throw_WhenParentHasAParent()
    {
        var boat = await _sut.CreateAsync(Request("Delta"));
        var oars = await _sut.CreateAsync(Request("Oars", parentId: boat.Id));
        var cover = await _sut.CreateAsync(Request("Cover"));

        await Should.ThrowAsync<BlueValidationException>(() => _sut.CreateAsync(Request("Other", parentId: oars.Id)));
        await Should.ThrowAsync<BlueValidationException>(() => _sut.UpdateAsync(cover.Id, Request("Cover", parentId: oars.Id)));
    }

    [Fact]
    public async Task UpdateAsync_Throws_WhenEquipmentWithChildrenGetsAParent()
    {
        var boat = await _sut.CreateAsync(Request("Delta"));
        await _sut.CreateAsync(Request("Oars", parentId: boat.Id));
        var trailer = await _sut.CreateAsync(Request("Trailer"));

        await Should.ThrowAsync<BlueValidationException>(() => _sut.UpdateAsync(boat.Id, Request("Delta", parentId: trailer.Id)));
    }

    [Fact]
    public async Task UpdateAsync_ChangesAndClearsParent()
    {
        var first = await _sut.CreateAsync(Request("First"));
        var second = await _sut.CreateAsync(Request("Second"));
        var oars = await _sut.CreateAsync(Request("Oars", parentId: first.Id));

        (await _sut.UpdateAsync(oars.Id, Request("Oars", parentId: second.Id))).ParentEquipmentName.ShouldBe("Second");
        (await _sut.UpdateAsync(oars.Id, Request("Oars"))).ParentEquipmentId.ShouldBeNull();
    }

    [Fact]
    public async Task DeleteAsync_DetachesChildren()
    {
        var boat = await _sut.CreateAsync(Request("Delta"));
        var oars = await _sut.CreateAsync(Request("Oars", parentId: boat.Id));
        Db.ChangeTracker.Clear();

        await _sut.DeleteAsync(boat.Id);

        (await Db.Equipment.AsNoTracking().SingleAsync(x => x.Id == oars.Id)).ParentEquipmentId.ShouldBeNull();
        (await Db.Equipment.IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == boat.Id)).DeletedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task LookupAsync_ReturnsAllEquipment_OrOnlyOutingPlannerEquipment()
    {
        var boatType = await AddEquipmentTypeAsync("Skiff", showInOutingPlanner: true);
        var oarType = await AddEquipmentTypeAsync("Scullriemen", showInOutingPlanner: false);
        var boat = await _sut.CreateAsync(Request("Delta", typeId: boatType.Id));
        var oars = await _sut.CreateAsync(Request("Oars", parentId: boat.Id, typeId: oarType.Id));
        var untyped = await _sut.CreateAsync(Request("Untyped"));

        var boatLookup = new EquipmentLookupDto(boat.Id, "Delta", boatType.Id, "Skiff", null);
        (await _sut.LookupAsync(outingPlannerOnly: false)).ShouldBe([
            boatLookup,
            new EquipmentLookupDto(oars.Id, "Oars", oarType.Id, "Scullriemen", boat.Id),
            new EquipmentLookupDto(untyped.Id, "Untyped", null, null, null),
        ]);
        (await _sut.LookupAsync(outingPlannerOnly: true)).ShouldBe([boatLookup]);
    }

    private static UpsertEquipmentRequest Request(string name, Guid? parentId = null, Guid? typeId = null) =>
        new(name, null, typeId, null, parentId, null, false, false, null, null, null, null, null);

    private async Task<EquipmentType> AddEquipmentTypeAsync(string name, bool showInOutingPlanner)
    {
        var type = new EquipmentType { Id = Guid.NewGuid(), Code = name, Name = name, ShowInOutingPlanner = showInOutingPlanner };
        Db.EquipmentTypes.Add(type);
        await Db.SaveChangesAsync();
        return type;
    }

    private async Task<ExamType> AddExamTypeAsync(string name)
    {
        var examType = new ExamType { Id = Guid.NewGuid(), Name = name, Description = string.Empty };
        Db.ExamTypes.Add(examType);
        await Db.SaveChangesAsync();
        return examType;
    }
}
