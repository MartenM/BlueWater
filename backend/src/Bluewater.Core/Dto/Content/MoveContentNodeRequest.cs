namespace Bluewater.Core.Dto.Content;

/// <summary>
/// Moves a node under <see cref="NewParentId"/> (null = root) at position <see cref="Index"/> among its
/// new siblings (clamped; 0 = first). Also used to reorder within the same parent.
/// </summary>
public record MoveContentNodeRequest(
    Guid? NewParentId,
    int Index,
    bool CreateRedirect);
