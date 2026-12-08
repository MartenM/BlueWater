using Bluewater.Domain.Models.Files;

namespace Bluewater.Infra.Options;

public class S3FileStorageOptions
{
    public string ServiceUrl { get; set; } = null!;
    public string Region { get; set; } = null!;
    public string Bucket { get; set; } = null!;
    public string AccessKey { get; set; } = null!;
    public string SecretKey { get; set; } = null!;

    /// <summary>Addresses buckets as host/bucket instead of bucket.host. Most self-hosted servers need this.</summary>
    public bool ForcePathStyle { get; set; }

    /// <summary>Optional per-category bucket and/or key prefix overrides.</summary>
    public Dictionary<FileCategory, S3CategoryOptions> Categories { get; set; } = new();
}

public class S3CategoryOptions
{
    /// <summary>Bucket for this category. Defaults to <see cref="S3FileStorageOptions.Bucket"/>.</summary>
    public string? Bucket { get; set; }

    /// <summary>Key prefix for this category. Defaults to the category's folder name; empty stores at the bucket root.</summary>
    public string? Prefix { get; set; }
}
