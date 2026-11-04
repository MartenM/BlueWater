using Bluewater.Domain.Auditing;
using Bluewater.Domain.Models.Clusters;

namespace Bluewater.Domain.Models.Content;

/// <summary>Member cluster whose members may edit the content of this node and all its descendants.</summary>
public class ContentNodeEditorCluster : IAuditableRelation
{
    public Guid ContentNodeId { get; set; }
    public ContentNode ContentNode { get; set; } = null!;

    public Guid MemberClusterId { get; set; }
    public MemberCluster MemberCluster { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
}
