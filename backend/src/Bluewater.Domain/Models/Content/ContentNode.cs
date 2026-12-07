using Bluewater.Domain.Auditing;

namespace Bluewater.Domain.Models.Content;

/// <summary>
/// A node in the admin-managed content tree. The tree drives the navbar and hosts CMS pages.
/// Archiving soft-deletes a whole subtree (DeletedAt) and stamps every node in it with the same
/// <see cref="ArchiveBatchId"/> so the subtree can be restored together.
/// </summary>
public class ContentNode : IAuditable
{
    public Guid Id { get; set; }

    public Guid? ParentId { get; set; }
    public ContentNode? Parent { get; set; }
    public ICollection<ContentNode> Children { get; set; } = new List<ContentNode>();

    public ContentNodeType Type { get; set; }
    public string MenuLabel { get; set; } = string.Empty;

    /// <summary>URL segment; required for Group and Page nodes, null for BuiltIn/External.</summary>
    public string? Slug { get; set; }

    public int SortOrder { get; set; }
    public bool ShowInMenu { get; set; } = true;
    public ContentVisibility Visibility { get; set; } = ContentVisibility.Public;

    public string? BuiltInRouteKey { get; set; }
    public string? ExternalUrl { get; set; }

    /// <summary>Optional Lucide icon name (kebab-case, e.g. "ship"), shown next to the label in the navbar.</summary>
    public string? Icon { get; set; }

    /// <summary>Unpublished draft title (Page only); null when there is no pending draft.</summary>
    public string? DraftTitle { get; set; }

    /// <summary>Unpublished draft TipTap JSON document (Page only); null when there is no pending draft.</summary>
    public string? DraftContentJson { get; set; }

    public DateTime? DraftUpdatedAt { get; set; }

    public Guid? ArchiveBatchId { get; set; }

    public ICollection<ContentNodeViewCluster> ViewClusters { get; set; } = new List<ContentNodeViewCluster>();
    public ICollection<ContentNodeEditorCluster> EditorClusters { get; set; } = new List<ContentNodeEditorCluster>();

    /// <summary>Published versions, append-only. The highest <see cref="PageRevision.Number"/> is the live one.</summary>
    public ICollection<PageRevision> Revisions { get; set; } = new List<PageRevision>();

    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
}
