using Bluewater.Infra.Options;
using Bluewater.Infra.Services.Abstractions;
using Microsoft.Extensions.Options;

namespace Bluewater.Infra.Services;

public class LocalFileContentStore : IFileContentStore
{
    private readonly IOptions<LocalFileStorageOptions> _options;

    public LocalFileContentStore(IOptions<LocalFileStorageOptions> options)
    {
        _options = options;
    }

    public async Task<long> WriteAsync(Guid id, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_options.Value.RootPath);
        var path = BuildPath(id);

        await using (var fileStream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true))
        {
            await content.CopyToAsync(fileStream, cancellationToken);
        }

        return new FileInfo(path).Length;
    }

    public Task<Stream> OpenReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var path = BuildPath(id);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"File '{id}' was not found on disk.", path);
        }

        Stream content = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096, useAsync: true);
        return Task.FromResult(content);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var path = BuildPath(id);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string BuildPath(Guid id) => Path.Combine(_options.Value.RootPath, id.ToString());
}
