namespace Bluewater.Core.Dto.Gallery;

/// <summary>
/// An album card in the overview. <see cref="Date"/> is the manual date or, when unset, the date of the
/// album's earliest photo. <see cref="CoverThumbnailVersion"/> is the cover's current thumbnail file id,
/// used as a cache-busting query parameter on the image URL. The agenda fields are null when the album
/// isn't linked or its agenda item has been deleted.
/// </summary>
public record AlbumSummaryDto(
    Guid Id,
    string Title,
    DateOnly? Date,
    int PhotoCount,
    Guid? CoverPhotoId,
    Guid? CoverThumbnailVersion,
    bool IsPublished,
    bool IsPublic,
    Guid? AgendaItemId,
    string? AgendaItemTitle);
