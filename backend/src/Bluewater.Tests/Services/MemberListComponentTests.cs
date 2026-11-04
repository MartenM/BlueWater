using System.Text.Json.Nodes;
using Bluewater.Core.Dto.Content;
using Bluewater.Core.Services.Content.Components;
using Bluewater.Domain.Models;
using Bluewater.Domain.Models.Groups;
using Bluewater.Tests.TestSupport;

namespace Bluewater.Tests.Services;

public class MemberListComponentTests : SqliteServiceTestBase
{
    private readonly IPageComponent _sut;

    public MemberListComponentTests()
    {
        _sut = GetService<PageComponentRegistry>().Find(MemberListComponent.ComponentName)!;
    }

    [Fact]
    public async Task ResolveDataAsync_ListsCurrentSeasonMembers_WithRoleFilterAndGenderedRoleNames()
    {
        var season = await CreateCurrentSeasonAsync();
        var oldSeason = new BlueSeason { Id = Guid.NewGuid(), StartDate = new DateOnly(2020, 1, 1), EndDate = new DateOnly(2020, 12, 31) };
        Db.Seasons.Add(oldSeason);

        var category = new UserGroupCategory { Id = Guid.NewGuid(), Name = "Cat", Description = "" };
        var role = new UserGroupCategoryRole { Id = Guid.NewGuid(), UserGroupCategoryId = category.Id, NamePlural = "Voorzitters", NameMasculine = "Voorzitter", NameFeminine = "Voorzitster" };
        var group = new UserGroup { Id = Guid.NewGuid(), Name = "Bestuur", Description = "", UserGroupCategoryId = category.Id };
        var current = new UserGroupInstance { Id = Guid.NewGuid(), UserGroupId = group.Id, SeasonId = season.Id };
        var previous = new UserGroupInstance { Id = Guid.NewGuid(), UserGroupId = group.Id, SeasonId = oldSeason.Id };
        Db.AddRange(category, role, group, current, previous);

        var chair = await CreateUserAsync("chair", "chair@example.com");
        chair.Firstname = "Anna"; chair.Surname = "Berg"; chair.SurnamePrefix = "van den"; chair.Gender = BlueUserSex.Female;
        var member = await CreateUserAsync("member", "member@example.com");
        member.Firstname = "Bram"; member.Surname = "Visser";
        var former = await CreateUserAsync("former", "former@example.com");
        Db.UserGroupInstanceMembers.AddRange(
            new UserGroupInstanceMember { UserGroupInstanceId = current.Id, UserId = chair.Id, UserGroupCategoryRoleId = role.Id },
            new UserGroupInstanceMember { UserGroupInstanceId = current.Id, UserId = member.Id },
            new UserGroupInstanceMember { UserGroupInstanceId = previous.Id, UserId = former.Id });
        await Db.SaveChangesAsync();

        var all = (await _sut.ResolveDataAsync(Settings(group.Id, null))).MemberList!;
        all.Members.Select(m => (m.DisplayName, m.RoleName)).ShouldBe([("Anna van den Berg", "Voorzitster"), ("Bram Visser", null)]);

        var chairs = (await _sut.ResolveDataAsync(Settings(group.Id, role.Id))).MemberList!;
        chairs.Members.ShouldHaveSingleItem().UserId.ShouldBe(chair.Id);
    }

    [Fact]
    public async Task ResolveDataAsync_ReturnsEmpty_ForMissingGroupOrSeason()
    {
        (await _sut.ResolveDataAsync(Settings(Guid.NewGuid(), null))).MemberList!.Members.ShouldBeEmpty();
        (await _sut.ResolveDataAsync(new JsonObject())).MemberList!.Members.ShouldBeEmpty();
    }

    [Fact]
    public void MemberEntry_ExposesNoContactDetails()
    {
        typeof(MemberListEntryDto).GetProperties().Select(p => p.Name)
            .ShouldBe(["UserId", "DisplayName", "RoleName", "HasPhoto"], ignoreOrder: true);
    }

    private static JsonObject Settings(Guid groupId, Guid? roleId) => new()
    {
        ["groupId"] = groupId.ToString(),
        ["roleId"] = roleId?.ToString(),
        ["showPhoto"] = true,
        ["showRole"] = true,
    };
}
