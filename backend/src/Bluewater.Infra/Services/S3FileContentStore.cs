using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Bluewater.Domain.Models.Files;
using Bluewater.Infra.Options;
using Bluewater.Infra.Services.Abstractions;
using Microsoft.Extensions.Options;

namespace Bluewater.Infra.Services;

/// <summary>
/// Stores content as <c>{prefix}/{id}.{extension}</c> in a bucket. Prefix and bucket default to the category's
/// folder name and <see cref="S3FileStorageOptions.Bucket"/>, and can be overridden per category.
/// </summary>
public class S3FileContentStore : IFileContentStore
{
    private readonly IAmazonS3 _s3;
    private readonly IOptions<S3FileStorageOptions> _options;

    public S3FileContentStore(IAmazonS3 s3, IOptions<S3FileStorageOptions> options)
    {
        _s3 = s3;
        _options = options;
    }

    public static IAmazonS3 CreateClient(S3FileStorageOptions options)
    {
        var config = new AmazonS3Config
        {
            ServiceURL = options.ServiceUrl,
            AuthenticationRegion = options.Region,
            ForcePathStyle = options.ForcePathStyle,
            // Some S3-compatible hosts reject the checksums the SDK sends by default.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        };

        return new AmazonS3Client(new BasicAWSCredentials(options.AccessKey, options.SecretKey), config);
    }

    public async Task<long> WriteAsync(FileCategory category, string fileName, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        // The SDK needs a known length, so a stream that can't seek is buffered first.
        await using var buffer = content.CanSeek ? null : new MemoryStream();
        if (buffer is not null)
        {
            await content.CopyToAsync(buffer, cancellationToken);
            buffer.Position = 0;
        }

        var input = buffer ?? content;
        var size = input.Length - input.Position;

        var (bucket, key) = Resolve(category, fileName);
        await _s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = input,
            ContentType = contentType,
            // Callers own the stream and may use it afterwards. PageAssetService reads its Length.
            AutoCloseStream = false,
            // Upload from the current position, as the local store does.
            AutoResetStreamPosition = false
        }, cancellationToken);

        return size;
    }

    public async Task<Stream> OpenReadAsync(FileCategory category, string fileName, CancellationToken cancellationToken = default)
    {
        var (bucket, key) = Resolve(category, fileName);
        try
        {
            var response = await _s3.GetObjectAsync(bucket, key, cancellationToken);
            return response.ResponseStream;
        }
        // A missing bucket is a deployment fault, so it must not look like a missing file.
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound && ex.ErrorCode != "NoSuchBucket")
        {
            throw new FileNotFoundException($"File '{key}' was not found in S3 bucket '{bucket}'.", key, ex);
        }
    }

    public async Task DeleteAsync(FileCategory category, string fileName, CancellationToken cancellationToken = default)
    {
        var (bucket, key) = Resolve(category, fileName);
        await _s3.DeleteObjectAsync(bucket, key, cancellationToken);
    }

    private (string Bucket, string Key) Resolve(FileCategory category, string fileName)
    {
        var options = _options.Value;
        var overrides = options.Categories.GetValueOrDefault(category);

        var bucket = string.IsNullOrWhiteSpace(overrides?.Bucket) ? options.Bucket : overrides.Bucket;
        var prefix = (overrides?.Prefix ?? category.ToFolderName()).Trim('/');

        return (bucket, prefix.Length == 0 ? fileName : $"{prefix}/{fileName}");
    }
}
