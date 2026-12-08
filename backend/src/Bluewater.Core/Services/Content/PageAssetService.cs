using Bluewater.Core.Dto.Content;
using Bluewater.Core.Exceptions;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Content;
using Bluewater.Domain.Models.Files;
using Bluewater.Infra.Context;
using Bluewater.Infra.Services.Abstractions;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Core.Services.Content;

public class PageAssetService : IPageAssetService
{
    public const long MaxUploadBytes = 25L * 1024 * 1024;

    /// <summary>Accepted extensions → (kind, content type we store and serve; the client's type is ignored).</summary>
    private static readonly Dictionary<string, (PageAssetKind Kind, string ContentType)> Accepted = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = (PageAssetKind.Image, "image/jpeg"),
        [".jpeg"] = (PageAssetKind.Image, "image/jpeg"),
        [".png"] = (PageAssetKind.Image, "image/png"),
        [".webp"] = (PageAssetKind.Image, "image/webp"),
        [".gif"] = (PageAssetKind.Image, "image/gif"),
        [".pdf"] = (PageAssetKind.Document, "application/pdf"),
        [".docx"] = (PageAssetKind.Document, "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
        [".xlsx"] = (PageAssetKind.Document, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
        [".pptx"] = (PageAssetKind.Document, "application/vnd.openxmlformats-officedocument.presentationml.presentation"),
        [".odt"] = (PageAssetKind.Document, "application/vnd.oasis.opendocument.text"),
        [".txt"] = (PageAssetKind.Document, "text/plain"),
    };

    private readonly BluewaterContext _db;
    private readonly IContentAccessService _access;
    private readonly IFileStorageService _fileStorage;
    private readonly IImageProcessingService _imageProcessing;
    private readonly IBackgroundJobClient _jobs;

    public PageAssetService(
        BluewaterContext db,
        IContentAccessService access,
        IFileStorageService fileStorage,
        IImageProcessingService imageProcessing,
        IBackgroundJobClient jobs)
    {
        _db = db;
        _access = access;
        _fileStorage = fileStorage;
        _imageProcessing = imageProcessing;
        _jobs = jobs;
    }

    public async Task<PageAssetDto> UploadAsync(Guid nodeId, Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        await EnsureCanEditAsync(nodeId);

        var safeName = Path.GetFileName(fileName);
        if (!Accepted.TryGetValue(Path.GetExtension(safeName), out var type))
            throw new BlueValidationException("Alleen afbeeldingen (JPG, PNG, WebP, GIF) en documenten (PDF, DOCX, XLSX, PPTX, ODT, TXT) zijn toegestaan.");

        var buffered = new MemoryStream();
        await content.CopyToAsync(buffered, cancellationToken);
        if (buffered.Length > MaxUploadBytes)
            throw new BlueValidationException($"Bestand is te groot (maximaal {MaxUploadBytes / (1024 * 1024)} MB).");

        // GIFs are served as-is (resizing would drop animation); other images get display/thumbnail variants.
        var process = type.Kind == PageAssetKind.Image && type.ContentType != "image/gif";
        buffered.Position = 0;
        if (process && !_imageProcessing.IsSupportedImage(buffered))
            throw new BlueValidationException("Dit bestand is geen geldige afbeelding.");

        buffered.Position = 0;
        var original = await _fileStorage.StoreAsync(type.Kind == PageAssetKind.Document ? FileCategory.Documents : FileCategory.PhotosFull, buffered, safeName, type.ContentType, cancellationToken);

        var asset = new PageAsset
        {
            Id = Guid.NewGuid(),
            ContentNodeId = nodeId,
            Kind = type.Kind,
            FileName = safeName,
            ContentType = type.ContentType,
            Size = buffered.Length,
            OriginalFileId = original.Id,
            Status = process ? PageAssetStatus.Processing : PageAssetStatus.Ready,
        };
        _db.PageAssets.Add(asset);
        await _db.SaveChangesAsync(cancellationToken);

        if (process)
            _jobs.Enqueue<PageAssetProcessingJob>(job => job.ExecuteAsync(asset.Id));

        return ToDto(asset);
    }

    public async Task<List<PageAssetDto>> ListAsync(Guid nodeId)
    {
        await EnsureCanEditAsync(nodeId);

        var assets = await _db.PageAssets.AsNoTracking()
            .Where(a => a.ContentNodeId == nodeId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
        return assets.Select(ToDto).ToList();
    }

    public async Task<(PageAsset Asset, StoredFile Metadata, Stream Content)> GetContentAsync(Guid assetId, PageAssetVariant variant, CancellationToken cancellationToken = default)
    {
        // The query filter already hides assets whose page is archived.
        var asset = await _db.PageAssets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken)
                    ?? throw NotFound(assetId);

        var ctx = await _access.GetContextAsync();
        var nodeId = asset.ContentNodeId;
        var allowed = ctx.CanEdit(nodeId) || (ctx.CanView(nodeId) && await IsPublishedAsync(nodeId, assetId));
        if (!allowed) throw NotFound(assetId);

        var fileId = asset.Kind == PageAssetKind.Document || asset.ContentType == "image/gif"
            ? asset.OriginalFileId
            : variant switch
            {
                PageAssetVariant.Display => asset.DisplayFileId,
                PageAssetVariant.Thumbnail => asset.ThumbnailFileId,
                _ => asset.OriginalFileId,
            } ?? throw new BlueNotFoundException($"Asset '{assetId}' has not been processed yet.");

        var (metadata, content) = await _fileStorage.RetrieveAsync(fileId, cancellationToken);
        return (asset, metadata, content);
    }

    private async Task<bool> IsPublishedAsync(Guid nodeId, Guid assetId)
    {
        var latest = await _db.PageRevisions
            .Where(r => r.ContentNodeId == nodeId)
            .OrderByDescending(r => r.Number)
            .Select(r => r.ContentJson)
            .FirstOrDefaultAsync();

        return latest != null && PageDocument.AssetIds(latest).Contains(assetId);
    }

    private async Task EnsureCanEditAsync(Guid nodeId)
    {
        var ctx = await _access.GetContextAsync();
        if (ctx.Tree.Find(nodeId) is not { Type: ContentNodeType.Page } || !ctx.CanEdit(nodeId))
            throw new BlueNotFoundException($"Page '{nodeId}' was not found.");
    }

    private static PageAssetDto ToDto(PageAsset a) =>
        new(a.Id, a.ContentNodeId, a.Kind, a.FileName, a.ContentType, a.Size, a.Status, a.CreatedAt);

    private static BlueNotFoundException NotFound(Guid id) => new($"Asset '{id}' was not found.");
}
