using Bluewater.Domain.Auditing;
using Bluewater.Domain.Models;

namespace Bluewater.Domain.Models.Gallery;

/// <summary>
/// "This member is in this photo". Proposed by any member with tagging rights (the submitter is
/// <see cref="CreatedByUserId"/>) and only shown once a moderator approves it. Uses a surrogate key rather
/// than IAuditableRelation because a rejected tag and a fresh pending re-proposal for the same member coexist.
/// </summary>
public class PhotoTag : IAuditable
{
    public Guid Id { get; set; }

    public Guid PhotoId { get; set; }
    public Photo Photo { get; set; } = null!;

    public Guid UserId { get; set; }
    public BlueUser User { get; set; } = null!;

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
