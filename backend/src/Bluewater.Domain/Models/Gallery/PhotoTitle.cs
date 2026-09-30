using Bluewater.Domain.Auditing;

namespace Bluewater.Domain.Models.Gallery;

/// <summary>
/// A caption proposed for a photo (the submitter is <see cref="CreatedByUserId"/>). At most one title per
/// photo is approved at a time; approving a new one rejects the previous.
/// </summary>
public class PhotoTitle : IAuditable
{
    public Guid Id { get; set; }

    public Guid PhotoId { get; set; }
    public Photo Photo { get; set; } = null!;

    public string Text { get; set; } = string.Empty;

    public ModerationStatus Status { get; set; } = ModerationStatus.Pending;
    public DateTime? ReviewedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
}
