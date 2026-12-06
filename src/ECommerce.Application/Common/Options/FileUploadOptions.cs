namespace ECommerce.Application.Common.Options;

public sealed class FileUploadOptions
{
    public const string SectionName = "FileUpload";

    /// <summary>Maximum size of a single image in bytes (default 5 MB).</summary>
    public long MaxImageSizeBytes { get; set; } = 5 * 1024 * 1024;
}
