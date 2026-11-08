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
}
