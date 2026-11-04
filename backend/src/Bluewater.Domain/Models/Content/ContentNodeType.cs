namespace Bluewater.Domain.Models.Content;

public enum ContentNodeType
{
    /// <summary>Menu-organising node without a page of its own; contributes its slug to descendant page paths.</summary>
    Group = 1,

    /// <summary>A CMS content page served under /page/&lt;slug path&gt;.</summary>
    Page = 2,

    /// <summary>Menu entry pointing at a built-in (hardcoded) route, picked from the route registry by key.</summary>
    BuiltIn = 3,

    /// <summary>Menu entry pointing at an external URL.</summary>
    External = 4,
}
