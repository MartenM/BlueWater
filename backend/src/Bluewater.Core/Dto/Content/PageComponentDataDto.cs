namespace Bluewater.Core.Dto.Content;

/// <summary>
/// Server-resolved data for one component node on a page. Exactly one of the component-specific
/// properties is set, matching <see cref="Name"/>; new components add their own nullable property.
/// </summary>
public record PageComponentDataDto(string Name, MemberListDataDto? MemberList);

public record MemberListDataDto(bool ShowPhoto, bool ShowRole, List<MemberListEntryDto> Members);

/// <summary>
/// A member shown by a memberList component. No contact details. When <see cref="HasPhoto"/> is true the
/// picture is served by GET /api/pages/{pageId}/members/{userId}/picture.
/// </summary>
public record MemberListEntryDto(Guid UserId, string DisplayName, string? RoleName, bool HasPhoto);
