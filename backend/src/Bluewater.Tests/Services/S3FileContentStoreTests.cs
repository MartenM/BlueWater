using Amazon.S3;
using Amazon.S3.Model;
using Bluewater.Infra.Options;
using Bluewater.Infra.Services;
using Bluewater.Tests.TestSupport;
using Microsoft.Extensions.Options;

namespace Bluewater.Tests.Services;

/// <summary>
/// Runs against a real S3 server, since a mock wouldn't catch signing, path-style or stream-closing
/// problems. Skipped unless BLUEWATER_TEST_S3_URL is set, e.g. to the SeaweedFS service in
/// tools/dev-tools/docker-compose.yml: http://localhost:8333
/// </summary>
public class S3FileContentStoreTests : IAsyncLifetime
{
    private const string ServerUrlVariable = "BLUEWATER_TEST_S3_URL";

    private static bool ServerConfigured => Environment.GetEnvironmentVariable(ServerUrlVariable) is not null;

    private readonly S3FileStorageOptions _options = new()
    {
        ServiceUrl = Environment.GetEnvironmentVariable(ServerUrlVariable) ?? "http://localhost:8333",
        Region = "us-east-1",
        Bucket = $"bluewater-test-{Guid.NewGuid():N}",
        AccessKey = "test",
        SecretKey = "test",
        ForcePathStyle = true
    };

    private readonly IAmazonS3 _client;
    private readonly S3FileContentStore _sut;

    public S3FileContentStoreTests()
    {
        _client = S3FileContentStore.CreateClient(_options);
        _sut = new S3FileContentStore(_client, Options.Create(_options));
    }

    public async Task InitializeAsync()
    {
        if (ServerConfigured)
        {
            await _client.PutBucketAsync(_options.Bucket);
        }
    }

    public async Task DisposeAsync()
    {
        if (ServerConfigured)
        {
            var objects = await _client.ListObjectsV2Async(new ListObjectsV2Request { BucketName = _options.Bucket });
            foreach (var item in objects.S3Objects ?? [])
            {
                await _client.DeleteObjectAsync(_options.Bucket, item.Key);
            }

            await _client.DeleteBucketAsync(_options.Bucket);
        }

        _client.Dispose();
    }

    [S3ServerFact]
    public async Task WriteAndRead_RoundTripsContent_AndReturnsSize()
    {
        var id = Guid.NewGuid();
        var bytes = "round trip"u8.ToArray();

        var size = await _sut.WriteAsync(id, new MemoryStream(bytes), "text/plain");

        size.ShouldBe(bytes.Length);
        (await ReadAllAsync(id)).ShouldBe(bytes);
    }

    [S3ServerFact]
    public async Task WriteAsync_StoresObjectUnderTheBareId()
    {
        var id = Guid.NewGuid();

        await _sut.WriteAsync(id, new MemoryStream([1]), "image/png");

        var objects = await _client.ListObjectsV2Async(new ListObjectsV2Request { BucketName = _options.Bucket });
        (objects.S3Objects ?? []).Select(o => o.Key).ShouldBe([id.ToString()]);
    }

    [S3ServerFact]
    public async Task WriteAsync_LeavesInputStreamOpen()
    {
        var input = new MemoryStream("stay open"u8.ToArray());

        await _sut.WriteAsync(Guid.NewGuid(), input, "text/plain");

        input.Length.ShouldBe(9); // Throws ObjectDisposedException if the SDK closed it.
    }

    [S3ServerFact]
    public async Task WriteAsync_UploadsFromCurrentPosition()
    {
        var id = Guid.NewGuid();
        var input = new MemoryStream("skip-keep"u8.ToArray()) { Position = 5 };

        var size = await _sut.WriteAsync(id, input, "text/plain");

        size.ShouldBe(4);
        (await ReadAllAsync(id)).ShouldBe("keep"u8.ToArray());
    }

    [S3ServerFact]
    public async Task WriteAsync_AcceptsNonSeekableStream()
    {
        var id = Guid.NewGuid();
        var bytes = "not seekable"u8.ToArray();

        var size = await _sut.WriteAsync(id, new NonSeekableStream(bytes), "text/plain");

        size.ShouldBe(bytes.Length);
        (await ReadAllAsync(id)).ShouldBe(bytes);
    }

    [S3ServerFact]
    public async Task WriteAsync_PreservesContentType()
    {
        var id = Guid.NewGuid();

        await _sut.WriteAsync(id, new MemoryStream([1, 2, 3]), "image/png");

        var metadata = await _client.GetObjectMetadataAsync(_options.Bucket, id.ToString());
        metadata.Headers.ContentType.ShouldBe("image/png");
    }

    [S3ServerFact]
    public async Task OpenReadAsync_Throws_WhenKeyIsMissing()
    {
        await Should.ThrowAsync<FileNotFoundException>(() => _sut.OpenReadAsync(Guid.NewGuid()));
    }

    [S3ServerFact]
    public async Task OpenReadAsync_DoesNotReportMissingBucketAsMissingFile()
    {
        var sut = new S3FileContentStore(_client, Options.Create(new S3FileStorageOptions { Bucket = $"missing-{Guid.NewGuid():N}" }));

        await Should.ThrowAsync<AmazonS3Exception>(() => sut.OpenReadAsync(Guid.NewGuid()));
    }

    [S3ServerFact]
    public async Task OpenReadAsync_ReleasesConnection_WhenStreamIsDisposedPartWayThrough()
    {
        var id = Guid.NewGuid();
        await _sut.WriteAsync(id, new MemoryStream(new byte[5 * 1024 * 1024]), "application/octet-stream");

        // With a single connection, a stream that didn't release it would block the next read.
        using var client = new AmazonS3Client(_options.AccessKey, _options.SecretKey, new AmazonS3Config
        {
            ServiceURL = _options.ServiceUrl,
            AuthenticationRegion = _options.Region,
            ForcePathStyle = _options.ForcePathStyle,
            MaxConnectionsPerServer = 1
        });
        var sut = new S3FileContentStore(client, Options.Create(_options));

        for (var i = 0; i < 3; i++)
        {
            await using var content = await sut.OpenReadAsync(id).WaitAsync(TimeSpan.FromSeconds(10));
            (await content.ReadAsync(new byte[1024])).ShouldBeGreaterThan(0);
        }
    }

    [S3ServerFact]
    public async Task DeleteAsync_RemovesObject()
    {
        var id = Guid.NewGuid();
        await _sut.WriteAsync(id, new MemoryStream([1]), "text/plain");

        await _sut.DeleteAsync(id);

        await Should.ThrowAsync<FileNotFoundException>(() => _sut.OpenReadAsync(id));
    }

    [S3ServerFact]
    public async Task DeleteAsync_DoesNothing_WhenKeyIsMissing()
    {
        await Should.NotThrowAsync(() => _sut.DeleteAsync(Guid.NewGuid()));
    }

    private async Task<byte[]> ReadAllAsync(Guid id)
    {
        await using var content = await _sut.OpenReadAsync(id);
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    private sealed class S3ServerFactAttribute : FactAttribute
    {
        public S3ServerFactAttribute()
        {
            if (!ServerConfigured)
            {
                Skip = $"Set {ServerUrlVariable} to run against a real S3 server.";
            }
        }
    }
}
