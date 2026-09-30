namespace Bluewater.Core.Dto.Gallery;

/// <summary>A member with an approved tag on a photo.</summary>
public record TaggedMemberDto(Guid UserId, string Fullname);
