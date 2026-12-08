using Bluewater.Domain.Models.Files;
using Bluewater.Infra.Context;
using Bluewater.Infra.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Infra.Services;

public class FileStorageService : IFileStorageService
{
    private readonly BluewaterContext _db;
    private readonly ICurrentUserAccessor _currentUserAccessor;
    private readonly IFileContentStore _contentStore;

    public FileStorageService(BluewaterContext db, ICurrentUserAccessor currentUserAccessor, IFileContentStore contentStore)
    {
        _db = db;
        _currentUserAccessor = currentUserAccessor;
        _contentStore = contentStore;
    }

    public async Task<StoredFile> StoreAsync(FileCategory category, Stream content, string originalFileName, string contentType, CancellationToken cancellationToken = default)
    {
        var extension = SanitizeExtension(originalFileName);
        var storedFile = new StoredFile
        {
            Id = Guid.NewGuid(),
            Category = category,
            OriginalFileName = originalFileName,
            Extension = extension,
            ContentType = contentType,
            UploadedAt = DateTime.UtcNow,
            UploadedByUserId = _currentUserAccessor.UserId ?? Guid.Empty
        };

        storedFile.SizeBytes = await _contentStore.WriteAsync(category, storedFile.StorageFileName, content, contentType, cancellationToken);

        _db.StoredFiles.Add(storedFile);
        await _db.SaveChangesAsync(cancellationToken);

        return storedFile;
    }

    public async Task<(StoredFile Metadata, Stream Content)> RetrieveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var metadata = await Find(id, cancellationToken);
        var content = await _contentStore.OpenReadAsync(metadata.Category, metadata.StorageFileName, cancellationToken);
        return (metadata, content);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var metadata = await Find(id, cancellationToken);

        _db.StoredFiles.Remove(metadata);
        await _db.SaveChangesAsync(cancellationToken);

        await _contentStore.DeleteAsync(metadata.Category, metadata.StorageFileName, cancellationToken);
    }

    private async Task<StoredFile> Find(Guid id, CancellationToken cancellationToken)
    {
        return await _db.StoredFiles.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new FileNotFoundException($"StoredFile '{id}' was not found.");
    }

    private static string SanitizeExtension(string originalFileName)
    {
        var extension = Path.GetExtension(originalFileName).TrimStart('.').ToLowerInvariant();
        return extension.Length > 0 && extension.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9')
            ? extension
            : "bin";
    }
}
