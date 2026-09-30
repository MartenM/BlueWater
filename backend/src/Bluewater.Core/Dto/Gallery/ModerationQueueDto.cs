namespace Bluewater.Core.Dto.Gallery;

/// <summary>All pending tags and titles, grouped by the member who submitted them.</summary>
public record ModerationQueueDto(IReadOnlyList<PendingTagGroupDto> Tags, IReadOnlyList<PendingTitleGroupDto> Titles);

public record PendingTagGroupDto(Guid SubmitterId, string SubmitterName, IReadOnlyList<PendingTagDto> Items);

public record PendingTitleGroupDto(Guid SubmitterId, string SubmitterName, IReadOnlyList<PendingTitleDto> Items);

public record PendingTagDto(
    Guid Id,
    Guid PhotoId,
    Guid? ThumbnailVersion,
    string AlbumTitle,
    Guid TaggedUserId,
    string TaggedUserName,
    DateTime CreatedAt);

public record PendingTitleDto(
    Guid Id,
    Guid PhotoId,
    Guid? ThumbnailVersion,
    string AlbumTitle,
    string Text,
    string? CurrentApprovedTitle,
    DateTime CreatedAt);
