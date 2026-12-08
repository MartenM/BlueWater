using Amazon.S3;
using Amazon.S3.Model;
using Bluewater.Domain.Models.Files;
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
    private const FileCategory Category = FileCategory.Documents;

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

    private readonly List<string> _extraBuckets = [];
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
            foreach (var bucket in _extraBuckets.Prepend(_options.Bucket))
            {
                foreach (var key in await ListKeysAsync(bucket))
                {
                    await _client.DeleteObjectAsync(bucket, key);
                }

                await _client.DeleteBucketAsync(bucket);
            }
        }

        _client.Dispose();
    }

    [S3ServerFact]
    public async Task WriteAndRead_RoundTripsContent_AndReturnsSize()
    {
        var name = NewName();
        var bytes = "round trip"u8.ToArray();

        var size = await _sut.WriteAsync(Category, name, new MemoryStream(bytes), "text/plain");

        size.ShouldBe(bytes.Length);
        (await ReadAllAsync(name)).ShouldBe(bytes);
    }

    [S3ServerFact]
    public async Task WriteAsync_StoresObjectUnderCategoryFolder_ByDefault()
    {
        var name = NewName();

        await _sut.WriteAsync(FileCategory.Icons, name, new MemoryStream([1]), "image/png");

        (await ListKeysAsync(_options.Bucket)).ShouldBe([$"icons/{name}"]);
    }

    [S3ServerFact]
    public async Task WriteAsync_UsesCategoryBucketAndPrefixOverride()
    {
        var otherBucket = $"bluewater-test-{Guid.NewGuid():N}";
        await _client.PutBucketAsync(otherBucket);
        _extraBuckets.Add(otherBucket);
        _options.Categories[FileCategory.PhotosThumbnails] = new S3CategoryOptions { Bucket = otherBucket, Prefix = "thumbs" };
        var name = NewName();

        await _sut.WriteAsync(FileCategory.PhotosThumbnails, name, new MemoryStream([1]), "image/jpeg");

        (await ListKeysAsync(otherBucket)).ShouldBe([$"thumbs/{name}"]);
        (await ListKeysAsync(_options.Bucket)).ShouldBeEmpty();
        (await ReadAllAsync(name, FileCategory.PhotosThumbnails)).ShouldBe([(byte)1]);
    }

    [S3ServerFact]
    public async Task WriteAsync_StoresAtBucketRoot_WhenPrefixOverrideIsEmpty()
    {
        _options.Categories[FileCategory.Documents] = new S3CategoryOptions { Prefix = "" };
        var name = NewName();

        await _sut.WriteAsync(FileCategory.Documents, name, new MemoryStream([1]), "application/pdf");

        (await ListKeysAsync(_options.Bucket)).ShouldBe([name]);
    }

    [S3ServerFact]
    public async Task WriteAsync_LeavesInputStreamOpen()
    {
        var input = new MemoryStream("stay open"u8.ToArray());

        await _sut.WriteAsync(Category, NewName(), input, "text/plain");

        input.Length.ShouldBe(9); // Throws ObjectDisposedException if the SDK closed it.
    }

    [S3ServerFact]
    public async Task WriteAsync_UploadsFromCurrentPosition()
    {
        var name = NewName();
        var input = new MemoryStream("skip-keep"u8.ToArray()) { Position = 5 };

        var size = await _sut.WriteAsync(Category, name, input, "text/plain");

        size.ShouldBe(4);
        (await ReadAllAsync(name)).ShouldBe("keep"u8.ToArray());
    }

    [S3ServerFact]
    public async Task WriteAsync_AcceptsNonSeekableStream()
    {
        var name = NewName();
        var bytes = "not seekable"u8.ToArray();

        var size = await _sut.WriteAsync(Category, name, new NonSeekableStream(bytes), "text/plain");

        size.ShouldBe(bytes.Length);
        (await ReadAllAsync(name)).ShouldBe(bytes);
    }

    [S3ServerFact]
    public async Task WriteAsync_PreservesContentType()
    {
        var name = NewName();

        await _sut.WriteAsync(Category, name, new MemoryStream([1, 2, 3]), "image/png");

        var metadata = await _client.GetObjectMetadataAsync(_options.Bucket, $"{Category.ToFolderName()}/{name}");
        metadata.Headers.ContentType.ShouldBe("image/png");
    }

    [S3ServerFact]
    public async Task OpenReadAsync_Throws_WhenKeyIsMissing()
    {
        await Should.ThrowAsync<FileNotFoundException>(() => _sut.OpenReadAsync(Category, NewName()));
    }

    [S3ServerFact]
    public async Task OpenReadAsync_DoesNotReportMissingBucketAsMissingFile()
    {
        var sut = new S3FileContentStore(_client, Options.Create(new S3FileStorageOptions { Bucket = $"missing-{Guid.NewGuid():N}" }));

        await Should.ThrowAsync<AmazonS3Exception>(() => sut.OpenReadAsync(Category, NewName()));
    }

    [S3ServerFact]
    public async Task OpenReadAsync_ReleasesConnection_WhenStreamIsDisposedPartWayThrough()
    {
        var name = NewName();
        await _sut.WriteAsync(Category, name, new MemoryStream(new byte[5 * 1024 * 1024]), "application/octet-stream");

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
            await using var content = await sut.OpenReadAsync(Category, name).WaitAsync(TimeSpan.FromSeconds(10));
            (await content.ReadAsync(new byte[1024])).ShouldBeGreaterThan(0);
        }
    }

    [S3ServerFact]
    public async Task DeleteAsync_RemovesObject()
    {
        var name = NewName();
        await _sut.WriteAsync(Category, name, new MemoryStream([1]), "text/plain");

        await _sut.DeleteAsync(Category, name);

        await Should.ThrowAsync<FileNotFoundException>(() => _sut.OpenReadAsync(Category, name));
    }

    [S3ServerFact]
    public async Task DeleteAsync_DoesNothing_WhenKeyIsMissing()
    {
        await Should.NotThrowAsync(() => _sut.DeleteAsync(Category, NewName()));
    }

    private static string NewName() => $"{Guid.NewGuid()}.bin";

    private async Task<List<string>> ListKeysAsync(string bucket)
    {
        var objects = await _client.ListObjectsV2Async(new ListObjectsV2Request { BucketName = bucket });
        return (objects.S3Objects ?? []).Select(o => o.Key).ToList();
    }

    private async Task<byte[]> ReadAllAsync(string name, FileCategory category = Category)
    {
        await using var content = await _sut.OpenReadAsync(category, name);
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
