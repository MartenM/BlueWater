using Bluewater.Core.Services.Abstractions;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;

namespace Bluewater.Core.Services.Gallery;

/// <summary>
/// Which albums (and therefore photos) the current caller may see. Gallery endpoints are open to
/// anonymous callers and decide visibility in-service, like NewsService:
/// managers see everything including drafts, GalleryView sees published albums, everyone else
/// (including anonymous visitors) only published albums explicitly marked public.
/// </summary>
public static class GalleryVisibility
{
    public static IQueryable<PhotoAlbum> VisibleAlbums(this IQueryable<PhotoAlbum> query, ICurrentUserService currentUser)
    {
        if (currentUser.HasPermission(BluePermission.GalleryManage))
        {
            return query;
        }

        return currentUser.HasPermission(BluePermission.GalleryView)
            ? query.Where(x => x.IsPublished)
            : query.Where(x => x.IsPublished && x.IsPublic);
    }

    public static IQueryable<Photo> VisiblePhotos(this IQueryable<Photo> query, ICurrentUserService currentUser)
    {
        if (currentUser.HasPermission(BluePermission.GalleryManage))
        {
            return query;
        }

        return currentUser.HasPermission(BluePermission.GalleryView)
            ? query.Where(x => x.Album.IsPublished)
            : query.Where(x => x.Album.IsPublished && x.Album.IsPublic);
    }
}
