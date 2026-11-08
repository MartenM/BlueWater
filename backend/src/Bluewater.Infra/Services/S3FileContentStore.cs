using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Bluewater.Infra.Options;
using Bluewater.Infra.Services.Abstractions;
using Microsoft.Extensions.Options;

namespace Bluewater.Infra.Services;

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

    public async Task<long> WriteAsync(Guid id, Stream content, string contentType, CancellationToken cancellationToken = default)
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

        await _s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _options.Value.Bucket,
            Key = id.ToString(),
            InputStream = input,
            ContentType = contentType,
            // Callers own the stream and may use it afterwards. PageAssetService reads its Length.
            AutoCloseStream = false,
            // Upload from the current position, as the local store does.
            AutoResetStreamPosition = false
        }, cancellationToken);

        return size;
    }

    public async Task<Stream> OpenReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _s3.GetObjectAsync(_options.Value.Bucket, id.ToString(), cancellationToken);
            return response.ResponseStream;
        }
        // A missing bucket is a deployment fault, so it must not look like a missing file.
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound && ex.ErrorCode != "NoSuchBucket")
        {
            throw new FileNotFoundException($"File '{id}' was not found in S3.", id.ToString(), ex);
        }
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _s3.DeleteObjectAsync(_options.Value.Bucket, id.ToString(), cancellationToken);
    }
}
