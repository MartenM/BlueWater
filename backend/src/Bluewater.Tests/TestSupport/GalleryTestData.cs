using Bluewater.Domain.Models;
using Bluewater.Domain.Models.Files;
using Bluewater.Domain.Models.Gallery;
using Bluewater.Infra.Context;

namespace Bluewater.Tests.TestSupport;

/// <summary>Album/photo/tag fixtures shared by the gallery tag, title and moderation test classes.</summary>
public static class GalleryTestData
{
    public static async Task<PhotoAlbum> CreateAlbumAsync(BluewaterContext db, bool isPublished = true, bool isPublic = false)
    {
        var album = new PhotoAlbum { Id = Guid.NewGuid(), Title = "Album", IsPublished = isPublished, IsPublic = isPublic };
        db.PhotoAlbums.Add(album);
        await db.SaveChangesAsync();
        return album;
    }

    /// <summary>A Ready photo with (metadata-only) stored files; no content is written to disk.</summary>
    public static async Task<Photo> CreatePhotoAsync(BluewaterContext db, Guid albumId, PhotoStatus status = PhotoStatus.Ready)
    {
        var original = AddFile(db);
        var photo = new Photo
        {
            Id = Guid.NewGuid(),
            AlbumId = albumId,
            OriginalFileId = original.Id,
            Status = status
        };

        if (status == PhotoStatus.Ready)
        {
            photo.DisplayFileId = AddFile(db).Id;
            photo.ThumbnailFileId = AddFile(db).Id;
        }

        db.Photos.Add(photo);
        await db.SaveChangesAsync();
        return photo;
    }

    public static async Task<BlueUser> CreateMemberAsync(BluewaterContext db, string firstname, string surname)
    {
        var user = new BlueUser
        {
            Id = Guid.NewGuid(),
            UserName = $"{firstname}.{surname}".ToLowerInvariant(),
            Email = $"{firstname}.{surname}@example.com".ToLowerInvariant(),
            Firstname = firstname,
            Surname = surname
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public static async Task<PhotoTag> AddTagAsync(BluewaterContext db, Guid photoId, Guid userId, ModerationStatus status)
    {
        var tag = new PhotoTag { Id = Guid.NewGuid(), PhotoId = photoId, UserId = userId, Status = status };
        db.PhotoTags.Add(tag);
        await db.SaveChangesAsync();
        return tag;
    }

    public static async Task<PhotoTitle> AddTitleAsync(BluewaterContext db, Guid photoId, string text, ModerationStatus status)
    {
        var title = new PhotoTitle { Id = Guid.NewGuid(), PhotoId = photoId, Text = text, Status = status };
        db.PhotoTitles.Add(title);
        await db.SaveChangesAsync();
        return title;
    }

    private static StoredFile AddFile(BluewaterContext db)
    {
        var file = new StoredFile
        {
            Id = Guid.NewGuid(),
            OriginalFileName = "photo.jpg",
            Extension = "jpg",
            ContentType = "image/jpeg",
            UploadedAt = DateTime.UtcNow
        };
        db.StoredFiles.Add(file);
        return file;
    }
}
