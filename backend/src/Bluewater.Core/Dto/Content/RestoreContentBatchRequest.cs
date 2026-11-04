namespace Bluewater.Core.Dto.Content;

/// <summary>
/// Restores an archived subtree. With <see cref="RestoreToOriginalParent"/> the root goes back under its
/// original parent (must still be live); otherwise under <see cref="NewParentId"/> (null = root).
/// </summary>
public record RestoreContentBatchRequest(
    bool RestoreToOriginalParent,
    Guid? NewParentId);
