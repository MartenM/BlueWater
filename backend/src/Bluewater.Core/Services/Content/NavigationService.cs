using Bluewater.Core.Dto.Content;
using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Content;

namespace Bluewater.Core.Services.Content;

public class NavigationService : INavigationService
{
    private readonly IContentAccessService _access;

    public NavigationService(IContentAccessService access)
    {
        _access = access;
    }

    public async Task<List<NavigationItemDto>> GetMenuAsync()
    {
        var context = await _access.GetContextAsync();
        return Build(context, context.Tree.Roots);
    }

    private static List<NavigationItemDto> Build(ContentAccessContext context, IEnumerable<ContentTreeNode> nodes)
    {
        var items = new List<NavigationItemDto>();

        foreach (var node in nodes)
        {
            // A hidden or inaccessible node takes its whole subtree out of the menu.
            if (!node.ShowInMenu || !context.CanView(node.Id)) continue;

            switch (node.Type)
            {
                case ContentNodeType.Group:
                    var children = Build(context, context.Tree.ChildrenOf(node.Id));
                    if (children.Count > 0)
                        items.Add(new NavigationItemDto(node.Id, node.MenuLabel, node.Icon, null, false, children));
                    break;

                case ContentNodeType.Page:
                    var href = context.Tree.PageHref(node.Id);
                    if (href != null)
                        items.Add(new NavigationItemDto(node.Id, node.MenuLabel, node.Icon, href, false,
                            Build(context, context.Tree.ChildrenOf(node.Id))));
                    break;

                case ContentNodeType.BuiltIn:
                    var route = BuiltInRouteRegistry.Find(node.BuiltInRouteKey);
                    if (route != null && context.CanOpen(route))
                        items.Add(new NavigationItemDto(node.Id, node.MenuLabel, node.Icon, route.Path, false, []));
                    break;

                case ContentNodeType.External:
                    if (!string.IsNullOrEmpty(node.ExternalUrl))
                        items.Add(new NavigationItemDto(node.Id, node.MenuLabel, node.Icon, node.ExternalUrl, true, []));
                    break;
            }
        }

        return items;
    }
}
