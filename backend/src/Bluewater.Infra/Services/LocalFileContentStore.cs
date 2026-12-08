using Bluewater.Domain.Models.Files;
using Bluewater.Infra.Options;
using Bluewater.Infra.Services.Abstractions;
using Microsoft.Extensions.Options;

namespace Bluewater.Infra.Services;

/// <summary>Stores content on disk as <c>{RootPath}/{category folder}/{id}.{extension}</c>.</summary>
public class LocalFileContentStore : IFileContentStore
{
    private readonly IOptions<LocalFileStorageOptions> _options;

    public LocalFileContentStore(IOptions<LocalFileStorageOptions> options)
    {
        _options = options;
    }

    public async Task<long> WriteAsync(FileCategory category, string fileName, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        var path = BuildPath(category, fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using (var fileStream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true))
        {
            await content.CopyToAsync(fileStream, cancellationToken);
        }

        return new FileInfo(path).Length;
    }

    public Task<Stream> OpenReadAsync(FileCategory category, string fileName, CancellationToken cancellationToken = default)
    {
        var path = BuildPath(category, fileName);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"File '{fileName}' was not found on disk.", path);
        }

        Stream content = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096, useAsync: true);
        return Task.FromResult(content);
    }

    public Task DeleteAsync(FileCategory category, string fileName, CancellationToken cancellationToken = default)
    {
        var path = BuildPath(category, fileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string BuildPath(FileCategory category, string fileName) =>
        Path.Combine(_options.Value.RootPath, category.ToFolderName(), fileName);
}
