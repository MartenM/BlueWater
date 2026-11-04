namespace Bluewater.Domain.Models.Content;

/// <summary>
/// Who may view a content node. Ordered from widest to narrowest: a node is only visible when the
/// caller passes the visibility of the node itself and of every ancestor.
/// </summary>
public enum ContentVisibility
{
    Public = 1,
    Members = 2,
    Restricted = 3,
}
