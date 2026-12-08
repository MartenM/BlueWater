using Bluewater.Core.Dto.AppSettings;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Tests.TestSupport;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Services;

public class AppSettingsServiceTests : SqliteServiceTestBase
{
    private readonly IAppSettingsService _sut;

    public AppSettingsServiceTests()
    {
        _sut = GetService<IAppSettingsService>();
    }

    [Fact]
    public async Task GetMaterialPlannerSettingsAsync_ReturnsSeededDefaults()
    {
        await CreateCurrentSeasonAsync();

        var result = await _sut.GetMaterialPlannerSettingsAsync();

        result.StartHour.ShouldBe(6);
        result.EndHour.ShouldBe(23);
    }

    [Fact]
    public async Task GetAsync_ReturnsDefaults()
    {
        await CreateCurrentSeasonAsync();

        var result = await _sut.GetAsync();

        result.ShouldBe(new SiteSettingsDto(true, 6, 23));
    }

    [Fact]
    public async Task GetAsync_Throws_WhenSettingsRowDoesNotExist()
    {
        await Should.ThrowAsync<BlueNotFoundException>(() => _sut.GetAsync());
    }

    [Fact]
    public async Task UpdateAsync_PersistsSettings()
    {
        await CreateCurrentSeasonAsync();

        var result = await _sut.UpdateAsync(new UpdateSiteSettingsRequest(false, 0, 24));

        result.ShouldBe(new SiteSettingsDto(false, 0, 24));
        var stored = await Db.AppSettings.AsNoTracking().SingleAsync();
        stored.LoginEnabled.ShouldBeFalse();
        stored.MaterialPlannerStartHour.ShouldBe(0);
        stored.MaterialPlannerEndHour.ShouldBe(24);
        (await _sut.GetMaterialPlannerSettingsAsync()).EndHour.ShouldBe(24);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(5, 25)]
    [InlineData(10, 10)]
    [InlineData(12, 8)]
    public async Task UpdateAsync_Throws_OnInvalidPlannerHours(int startHour, int endHour)
    {
        await CreateCurrentSeasonAsync();

        await Should.ThrowAsync<ValidationException>(() =>
            _sut.UpdateAsync(new UpdateSiteSettingsRequest(true, startHour, endHour)));
    }
}
