using Bluewater.Core.Dto.Featured;
using Bluewater.Domain.Models.Agenda;
using Bluewater.Domain.Models.Featured;
using Bluewater.Infra.Context;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Featured;

/// <summary>Agenda items have no privacy flag, so everyone sees them. The carousel shows the next upcoming ones.</summary>
public class AgendaItemFeaturedSource : IFeaturedContentSource
{
    private const int LatestCount = 2;

    private readonly BluewaterContext _db;

    public AgendaItemFeaturedSource(BluewaterContext db)
    {
        _db = db;
    }

    public FeaturedContentType Type => FeaturedContentType.AgendaItem;

    public async Task<IReadOnlyDictionary<Guid, FeaturedItemDto>> ResolveAsync(IReadOnlyCollection<Guid> ids)
    {
        var items = await _db.AgendaItems.Where(x => ids.Contains(x.Id)).ToListAsync();
        return items.ToDictionary(x => x.Id, ToDto);
    }

    public async Task<IReadOnlyList<FeaturedItemDto>> GetLatestAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var items = await _db.AgendaItems
            .Where(x => (x.EndDate ?? x.Date) >= today)
            .OrderBy(x => x.Date).ThenBy(x => x.Time)
            .Take(LatestCount)
            .ToListAsync();

        return items.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetTitlesAsync(IReadOnlyCollection<Guid> ids) =>
        await _db.AgendaItems.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Title);

    private FeaturedItemDto ToDto(AgendaItem x) =>
        new(null, Type, x.Id, x.Title, FeaturedText.Summarize(x.Description), $"/agenda/{x.Id}", null, x.Date);
}
