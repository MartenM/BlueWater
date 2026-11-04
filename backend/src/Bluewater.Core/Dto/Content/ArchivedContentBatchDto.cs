using Bluewater.Domain.Models.Content;

namespace Bluewater.Core.Dto.Content;

/// <summary>
/// One archive action: a subtree archived together, identified by its batch id and represented by its
/// root node. <see cref="OriginalParentAvailable"/> is false when the original parent is itself gone,
/// in which case a restore needs an explicit new parent (or root).
/// </summary>
public record ArchivedContentBatchDto(
    Guid BatchId,
    Guid RootNodeId,
    string RootLabel,
    ContentNodeType RootType,
    int NodeCount,
    DateTime ArchivedAt,
    Guid? ArchivedByUserId,
    string? ArchivedByName,
    Guid? OriginalParentId,
    string? OriginalParentLabel,
    bool OriginalParentAvailable);
