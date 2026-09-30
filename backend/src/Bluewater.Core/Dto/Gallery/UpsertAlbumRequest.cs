namespace Bluewater.Core.Dto.Gallery;

public record UpsertAlbumRequest(string Title, DateOnly? Date, bool IsPublic, Guid? AgendaItemId = null);
