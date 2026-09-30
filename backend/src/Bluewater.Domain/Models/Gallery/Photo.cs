using Bluewater.Domain.Auditing;

namespace Bluewater.Domain.Models.Gallery;

public class Photo : IAuditable
{
    public Guid Id { get; set; }

    public Guid AlbumId { get; set; }
    public PhotoAlbum Album { get; set; } = null!;

    public Guid OriginalFileId { get; set; }
    public Guid? DisplayFileId { get; set; }
    public Guid? ThumbnailFileId { get; set; }

    public PhotoStatus Status { get; set; } = PhotoStatus.Processing;
    public string? FailureReason { get; set; }

    /// <summary>EXIF DateTimeOriginal, falling back to the upload time once processed.</summary>
    public DateTime? TakenAt { get; set; }

    public int ViewCount { get; set; }

    public ICollection<PhotoTag> Tags { get; set; } = new List<PhotoTag>();
    public ICollection<PhotoTitle> Titles { get; set; } = new List<PhotoTitle>();

    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
}
