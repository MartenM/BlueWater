namespace Bluewater.Domain.Models.Content;

/// <summary>
/// Opt-in, temporary redirect from a page's former path to its current location, created when a
/// page (or an ancestor) is moved or re-slugged. Ignored once <see cref="ExpiresAt"/> has passed.
/// </summary>
public class PageRedirect
{
    public Guid Id { get; set; }

    /// <summary>Former slug path without the "/page/" prefix or leading slash, e.g. "over/bestuur".</summary>
    public string OldPath { get; set; } = string.Empty;

    public Guid ContentNodeId { get; set; }
    public ContentNode ContentNode { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}
