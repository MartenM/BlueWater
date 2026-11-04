using Bluewater.Domain.Auditing;

namespace Bluewater.Domain.Models.Content;

/// <summary>
/// An image or document uploaded into (and owned by) exactly one page. Served only to callers who
/// may view the owning page (or edit it, for draft-only assets); hidden while the page is archived.
/// </summary>
public class PageAsset : IAuditable
{
    public Guid Id { get; set; }

    public Guid ContentNodeId { get; set; }
    public ContentNode ContentNode { get; set; } = null!;

    public PageAssetKind Kind { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }

    public Guid OriginalFileId { get; set; }
    public Guid? DisplayFileId { get; set; }
    public Guid? ThumbnailFileId { get; set; }

    public PageAssetStatus Status { get; set; } = PageAssetStatus.Processing;
    public string? FailureReason { get; set; }

    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
}
