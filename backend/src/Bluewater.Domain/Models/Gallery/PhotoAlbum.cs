using Bluewater.Domain.Auditing;
using Bluewater.Domain.Models.Agenda;

namespace Bluewater.Domain.Models.Gallery;

public class PhotoAlbum : IAuditable
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>Manual date override; when null the album date is derived from its photos' TakenAt.</summary>
    public DateOnly? Date { get; set; }

    /// <summary>False while the album is a draft (only visible to gallery managers).</summary>
    public bool IsPublished { get; set; }

    /// <summary>True when the album is visible to anonymous visitors; members-only otherwise.</summary>
    public bool IsPublic { get; set; }

    /// <summary>Optional agenda item (event) this album belongs to.</summary>
    public Guid? AgendaItemId { get; set; }
    public AgendaItem? AgendaItem { get; set; }

    public ICollection<Photo> Photos { get; set; } = new List<Photo>();

    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
}
