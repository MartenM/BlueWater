namespace Bluewater.Domain.Models.Files;

/// <summary>
/// What a stored file is used for. Decides where its content lives within the storage provider
/// (a folder on local disk, a key prefix and optionally its own bucket on S3).
/// </summary>
public enum FileCategory
{
    Icons,
    Branding,
    ProfilePictures,
    PhotosFull,
    PhotosDisplay,
    PhotosThumbnails,
    Documents
}

public static class FileCategoryExtensions
{
    /// <summary>The folder (local) or default key prefix (S3) for the category.</summary>
    public static string ToFolderName(this FileCategory category) => category switch
    {
        FileCategory.Icons => "icons",
        FileCategory.Branding => "branding",
        FileCategory.ProfilePictures => "profile-pictures",
        FileCategory.PhotosFull => "photos-full",
        FileCategory.PhotosDisplay => "photos-display",
        FileCategory.PhotosThumbnails => "photos-thumbnails",
        FileCategory.Documents => "documents",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null)
    };
}
