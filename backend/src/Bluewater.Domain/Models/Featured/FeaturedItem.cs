using Bluewater.Domain.Auditing;
using Bluewater.Domain.Models.Files;

namespace Bluewater.Domain.Models.Featured;

/// <summary>
/// A pin of existing content (news post, agenda item, album, signup) in the homepage "Uitgelicht" block.
/// <see cref="ContentId"/> is polymorphic over <see cref="ContentType"/>, so it has no FK; content that is
/// later deleted or hidden from the caller is simply skipped when the block is resolved.
/// </summary>
public class FeaturedItem : IAuditable
{
    public Guid Id { get; set; }

    public FeaturedContentType ContentType { get; set; }
    public Guid ContentId { get; set; }

    /// <summary>Optional custom image, overriding the content's own image (e.g. an album cover).</summary>
    public Guid? ThumbnailFileId { get; set; }
    public StoredFile? ThumbnailFile { get; set; }

    /// <summary>UTC; null means "from now".</summary>
    public DateTime? StartsAt { get; set; }

    /// <summary>UTC; null means "never expires".</summary>
    public DateTime? ExpiresAt { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
}
