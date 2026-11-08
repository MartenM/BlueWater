namespace Bluewater.Infra.Services.Abstractions;

/// <summary>
/// Stores file bytes by StoredFile id. <see cref="IFileStorageService"/> owns the StoredFile metadata on top of this.
/// </summary>
public interface IFileContentStore
{
    /// <returns>The number of bytes written.</returns>
    Task<long> WriteAsync(Guid id, Stream content, string contentType, CancellationToken cancellationToken = default);

    /// <exception cref="FileNotFoundException">No content exists for <paramref name="id"/>.</exception>
    Task<Stream> OpenReadAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Does nothing when no content exists for <paramref name="id"/>.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
