namespace ECommerce.Application.Common.Abstractions;

/// <summary>
/// Abstraction over binary file storage. The MVP uses the local disk;
/// S3 / MinIO / Azure Blob implementations can replace it without touching the application layer.
/// </summary>
public interface IFileStorage
{
    /// <summary>Stores the content and returns the storage key (relative path / object key).</summary>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);

    /// <summary>Returns the URL a browser can use to load the file.</summary>
    string GetPublicUrl(string storageKey);
}
