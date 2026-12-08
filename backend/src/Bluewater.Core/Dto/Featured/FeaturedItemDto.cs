using Bluewater.Domain.Models.Featured;

namespace Bluewater.Core.Dto.Featured;

/// <summary>
/// One card in the homepage "Uitgelicht" block. <see cref="PinId"/> is null for automatically picked items.
/// <see cref="Href"/> is a frontend route (e.g. <c>/gallery/{id}</c>). <see cref="ImageUrl"/> is a path relative
/// to the API base URL (e.g. <c>/api/featured/pins/{id}/thumbnail?v=...</c>), or null when there is no image.
/// <see cref="Date"/> is the agenda date, the album date or a signup's closing date, when known.
/// </summary>
public record FeaturedItemDto(
    Guid? PinId,
    FeaturedContentType Type,
    Guid ContentId,
    string Title,
    string? Summary,
    string Href,
    string? ImageUrl,
    DateOnly? Date);
