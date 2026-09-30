namespace Bluewater.Core.Dto.Gallery;

/// <summary>Approves or rejects a batch of pending tags or titles. Ids that are not (or no longer) pending are ignored.</summary>
public record ReviewRequest(IReadOnlyList<Guid> Ids, bool Approve);
