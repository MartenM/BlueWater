namespace Bluewater.Domain.Models.Content;

/// <summary>An immutable published version of a page's title and content.</summary>
public class PageRevision
{
    public Guid Id { get; set; }

    public Guid ContentNodeId { get; set; }
    public ContentNode ContentNode { get; set; } = null!;

    /// <summary>1-based, increasing per page. The highest number is the published version.</summary>
    public int Number { get; set; }

    public string Title { get; set; } = string.Empty;
    public string ContentJson { get; set; } = string.Empty;

    public DateTime PublishedAt { get; set; }
    public Guid? PublishedByUserId { get; set; }
}
