namespace Bluewater.Core.Dto.Gallery;

public record AlbumDto(
    Guid Id,
    string Title,
    DateOnly? Date,
    bool IsPublished,
    bool IsPublic,
    Guid? AgendaItemId,
    string? AgendaItemTitle,
    DateOnly? AgendaItemDate,
    List<AlbumPhotoDto> Photos);
