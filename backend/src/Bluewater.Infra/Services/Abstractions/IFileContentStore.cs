using Bluewater.Domain.Models.Files;

namespace Bluewater.Infra.Services.Abstractions;

/// <summary>
/// Stores file bytes by category and file name (<c>{id}.{extension}</c>). <see cref="IFileStorageService"/> owns the StoredFile metadata on top of this.
/// </summary>
public interface IFileContentStore
{
    /// <returns>The number of bytes written.</returns>
    Task<long> WriteAsync(FileCategory category, string fileName, Stream content, string contentType, CancellationToken cancellationToken = default);

    /// <exception cref="FileNotFoundException">No content exists for <paramref name="fileName"/> in <paramref name="category"/>.</exception>
    Task<Stream> OpenReadAsync(FileCategory category, string fileName, CancellationToken cancellationToken = default);

    /// <summary>Does nothing when no content exists for <paramref name="fileName"/> in <paramref name="category"/>.</summary>
    Task DeleteAsync(FileCategory category, string fileName, CancellationToken cancellationToken = default);
}
