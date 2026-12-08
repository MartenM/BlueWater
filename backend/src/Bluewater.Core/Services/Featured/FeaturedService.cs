using Bluewater.Core.Dto.Featured;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Featured;
using Bluewater.Domain.Models.Files;
using Bluewater.Domain.Models.Groups;
using Bluewater.Infra.Context;
using Bluewater.Infra.Services.Abstractions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Featured;

/// <summary>
/// Resolves the homepage "Uitgelicht" block. Active pins (within their start/expiry window) win, in
/// <see cref="FeaturedItem.SortOrder"/> order, dropping any whose content the caller can't see. Without a
/// visible pin the block falls back to an automatic carousel: the latest items of every
/// <see cref="IFeaturedContentSource"/>, interleaved so no single kind dominates.
/// </summary>
public class FeaturedService : IFeaturedService
{
    public const int MaxCarouselItems = 6;
    public const long MaxThumbnailBytes = 10L * 1024 * 1024;

    /// <summary>Interleaving order of the automatic carousel; types not listed go last.</summary>
    private static readonly FeaturedContentType[] CarouselOrder =
        [FeaturedContentType.PhotoAlbum, FeaturedContentType.Signup, FeaturedContentType.AgendaItem, FeaturedContentType.NewsPost];

    private static readonly HashSet<string> ThumbnailContentTypes =
        new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp" };

    private readonly BluewaterContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _fileStorage;
    private readonly IImageProcessingService _imageProcessing;
    private readonly IValidator<UpsertFeaturedPinRequest> _validator;
    private readonly Dictionary<FeaturedContentType, IFeaturedContentSource> _sources;

    public FeaturedService(
        BluewaterContext db,
        ICurrentUserService currentUser,
        IFileStorageService fileStorage,
        IImageProcessingService imageProcessing,
        IValidator<UpsertFeaturedPinRequest> validator,
        IEnumerable<IFeaturedContentSource> sources)
    {
        _db = db;
        _currentUser = currentUser;
        _fileStorage = fileStorage;
        _imageProcessing = imageProcessing;
        _validator = validator;
        _sources = sources.ToDictionary(x => x.Type);
    }

    public async Task<FeaturedBlockDto> GetBlockAsync()
    {
        var now = DateTime.UtcNow;
        var pins = await _db.FeaturedItems
            .AsNoTracking()
            .Where(x => (x.StartsAt == null || x.StartsAt <= now) && (x.ExpiresAt == null || x.ExpiresAt > now))
            .OrderBy(x => x.SortOrder).ThenBy(x => x.CreatedAt)
            .ToListAsync();

        var pinned = await ResolvePinsAsync(pins);
        if (pinned.Count > 0)
        {
            return new FeaturedBlockDto(true, pinned);
        }

        return new FeaturedBlockDto(false, await GetCarouselAsync());
    }

    public async Task<List<FeaturedPinDto>> ListPinsAsync()
    {
        var pins = await _db.FeaturedItems
            .AsNoTracking()
            .OrderBy(x => x.SortOrder).ThenBy(x => x.CreatedAt)
            .ToListAsync();

        var titles = await GetTitlesAsync(pins);
        var now = DateTime.UtcNow;
        return pins.Select(x => ToPinDto(x, titles, now)).ToList();
    }

    public async Task<FeaturedPinDto> GetPinAsync(Guid id) => await ToPinDtoAsync(await FindAsync(id));

    public async Task<FeaturedPinDto> CreatePinAsync(UpsertFeaturedPinRequest request)
    {
        await _validator.ValidateAndThrowAsync(request);

        var pin = new FeaturedItem { Id = Guid.NewGuid() };
        Apply(pin, request);

        _db.FeaturedItems.Add(pin);
        await _db.SaveChangesAsync();

        return await ToPinDtoAsync(pin);
    }

    public async Task<FeaturedPinDto> UpdatePinAsync(Guid id, UpsertFeaturedPinRequest request)
    {
        await _validator.ValidateAndThrowAsync(request);
        var pin = await FindAsync(id);

        Apply(pin, request);
        await _db.SaveChangesAsync();

        return await ToPinDtoAsync(pin);
    }

    public async Task DeletePinAsync(Guid id)
    {
        var pin = await FindAsync(id);
        var thumbnailFileId = pin.ThumbnailFileId;

        pin.ThumbnailFileId = null;
        _db.FeaturedItems.Remove(pin);
        await _db.SaveChangesAsync();

        if (thumbnailFileId is not null)
        {
            await _fileStorage.DeleteAsync(thumbnailFileId.Value);
        }
    }

    public async Task<FeaturedPinDto> SetThumbnailAsync(Guid id, Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        var pin = await FindAsync(id);

        if (!ThumbnailContentTypes.Contains(contentType))
        {
            throw new BlueValidationException("De afbeelding moet een JPEG, PNG of WebP zijn.");
        }

        var buffered = new MemoryStream();
        await content.CopyToAsync(buffered, cancellationToken);
        if (buffered.Length > MaxThumbnailBytes)
        {
            throw new BlueValidationException($"De afbeelding is te groot (maximaal {MaxThumbnailBytes / (1024 * 1024)} MB).");
        }

        buffered.Position = 0;
        if (!_imageProcessing.IsSupportedImage(buffered))
        {
            throw new BlueValidationException("Het bestand is geen geldige afbeelding.");
        }

        var oldFileId = pin.ThumbnailFileId;

        buffered.Position = 0;
        var stored = await _fileStorage.StoreAsync(FileCategory.PhotosThumbnails, buffered, fileName, contentType, cancellationToken);

        pin.ThumbnailFileId = stored.Id;
        await _db.SaveChangesAsync(cancellationToken);

        if (oldFileId is not null)
        {
            await _fileStorage.DeleteAsync(oldFileId.Value, cancellationToken);
        }

        return await ToPinDtoAsync(pin);
    }

    public async Task<FeaturedPinDto> ClearThumbnailAsync(Guid id)
    {
        var pin = await FindAsync(id);
        var oldFileId = pin.ThumbnailFileId;

        if (oldFileId is not null)
        {
            pin.ThumbnailFileId = null;
            await _db.SaveChangesAsync();
            await _fileStorage.DeleteAsync(oldFileId.Value);
        }

        return await ToPinDtoAsync(pin);
    }

    public async Task<(StoredFile Metadata, Stream Content)> GetThumbnailAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var pin = await _db.FeaturedItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (pin?.ThumbnailFileId is null)
        {
            throw new BlueNotFoundException($"FeaturedItem '{id}' has no thumbnail.");
        }

        if (!_currentUser.HasPermission(BluePermission.FeaturedManage))
        {
            var visible = await SourceFor(pin.ContentType).ResolveAsync([pin.ContentId]);
            if (!visible.ContainsKey(pin.ContentId))
            {
                throw new BlueNotFoundException($"FeaturedItem '{id}' has no thumbnail.");
            }
        }

        return await _fileStorage.RetrieveAsync(pin.ThumbnailFileId.Value, cancellationToken);
    }

    private async Task<List<FeaturedItemDto>> ResolvePinsAsync(List<FeaturedItem> pins)
    {
        var resolved = new Dictionary<FeaturedContentType, IReadOnlyDictionary<Guid, FeaturedItemDto>>();
        foreach (var group in pins.GroupBy(x => x.ContentType))
        {
            if (_sources.TryGetValue(group.Key, out var source))
            {
                resolved[group.Key] = await source.ResolveAsync(group.Select(x => x.ContentId).Distinct().ToList());
            }
        }

        var items = new List<FeaturedItemDto>();
        foreach (var pin in pins)
        {
            if (resolved.TryGetValue(pin.ContentType, out var byId) && byId.TryGetValue(pin.ContentId, out var item))
            {
                items.Add(item with
                {
                    PinId = pin.Id,
                    ImageUrl = pin.ThumbnailFileId is not null ? ThumbnailUrl(pin) : item.ImageUrl
                });
            }
        }

        return items;
    }

    private async Task<List<FeaturedItemDto>> GetCarouselAsync()
    {
        var perSource = new List<Queue<FeaturedItemDto>>();
        foreach (var source in _sources.Values.OrderBy(x => CarouselRank(x.Type)))
        {
            perSource.Add(new Queue<FeaturedItemDto>(await source.GetLatestAsync()));
        }

        var items = new List<FeaturedItemDto>();
        while (items.Count < MaxCarouselItems && perSource.Any(q => q.Count > 0))
        {
            foreach (var queue in perSource.Where(q => q.Count > 0))
            {
                if (items.Count == MaxCarouselItems)
                {
                    break;
                }

                items.Add(queue.Dequeue());
            }
        }

        return items;
    }

    private static int CarouselRank(FeaturedContentType type)
    {
        var index = Array.IndexOf(CarouselOrder, type);
        return index < 0 ? int.MaxValue : index;
    }

    private IFeaturedContentSource SourceFor(FeaturedContentType type) =>
        _sources.TryGetValue(type, out var source)
            ? source
            : throw new InvalidOperationException($"No featured content source registered for '{type}'.");

    private async Task<Dictionary<(FeaturedContentType, Guid), string>> GetTitlesAsync(IEnumerable<FeaturedItem> pins)
    {
        var titles = new Dictionary<(FeaturedContentType, Guid), string>();
        foreach (var group in pins.GroupBy(x => x.ContentType))
        {
            var byId = await SourceFor(group.Key).GetTitlesAsync(group.Select(x => x.ContentId).Distinct().ToList());
            foreach (var (contentId, title) in byId)
            {
                titles[(group.Key, contentId)] = title;
            }
        }

        return titles;
    }

    private async Task<FeaturedPinDto> ToPinDtoAsync(FeaturedItem pin) =>
        ToPinDto(pin, await GetTitlesAsync([pin]), DateTime.UtcNow);

    private static FeaturedPinDto ToPinDto(FeaturedItem pin, Dictionary<(FeaturedContentType, Guid), string> titles, DateTime now)
    {
        var status = pin.ExpiresAt is { } expires && expires <= now ? FeaturedPinStatus.Expired
            : pin.StartsAt is { } starts && starts > now ? FeaturedPinStatus.Scheduled
            : FeaturedPinStatus.Active;

        return new FeaturedPinDto(
            pin.Id,
            pin.ContentType,
            pin.ContentId,
            titles.GetValueOrDefault((pin.ContentType, pin.ContentId)),
            pin.ThumbnailFileId is not null ? ThumbnailUrl(pin) : null,
            pin.StartsAt,
            pin.ExpiresAt,
            pin.SortOrder,
            status);
    }

    private static string ThumbnailUrl(FeaturedItem pin) => $"/api/featured/pins/{pin.Id}/thumbnail?v={pin.ThumbnailFileId}";

    private static void Apply(FeaturedItem pin, UpsertFeaturedPinRequest request)
    {
        pin.ContentType = request.ContentType;
        pin.ContentId = request.ContentId;
        pin.StartsAt = AsUtc(request.StartsAt);
        pin.ExpiresAt = AsUtc(request.ExpiresAt);
        pin.SortOrder = request.SortOrder;
    }

    private static DateTime? AsUtc(DateTime? value) => value switch
    {
        null => null,
        { Kind: DateTimeKind.Utc } utc => utc,
        { Kind: DateTimeKind.Unspecified } unspecified => DateTime.SpecifyKind(unspecified, DateTimeKind.Utc),
        { } local => local.ToUniversalTime()
    };

    private async Task<FeaturedItem> FindAsync(Guid id) =>
        await _db.FeaturedItems.FirstOrDefaultAsync(x => x.Id == id)
        ?? throw new BlueNotFoundException($"FeaturedItem '{id}' was not found.");
}
