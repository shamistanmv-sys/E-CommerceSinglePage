using ECommerce.Application.Common.Exceptions;

namespace ECommerce.Application.Common.Files;

/// <summary>Transport-neutral representation of an uploaded file (the API layer maps IFormFile to this).</summary>
public sealed record UploadedFile(string FileName, long Length, Stream Content);

public sealed class FileUploadOptions
{
    public const string SectionName = "FileUpload";

    /// <summary>Maximum size of a single image in bytes (default 5 MB).</summary>
    public long MaxImageSizeBytes { get; set; } = 5 * 1024 * 1024;
}

/// <summary>
/// Validates images by extension AND by file signature ("magic bytes"), so a renamed
/// executable or script cannot be uploaded as an image.
/// </summary>
public static class ImageFileInspector
{
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static readonly IReadOnlyCollection<string> AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    /// <summary>Validates the file and returns the normalized extension to store it with.</summary>
    public static async Task<string> ValidateAsync(UploadedFile file, long maxSizeBytes, CancellationToken cancellationToken)
    {
        if (file.Length <= 0)
            throw new InvalidFileException($"'{file.FileName}' faylı boşdur.");

        if (file.Length > maxSizeBytes)
            throw new InvalidFileException(
                $"'{file.FileName}' faylı çox böyükdür. Maksimum ölçü: {maxSizeBytes / (1024 * 1024)} MB.", tooLarge: true);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            throw new InvalidFileException($"'{file.FileName}' faylının tipi dəstəklənmir. İcazə verilən tiplər: JPG, PNG, WEBP.");

        var header = new byte[12];
        var read = await ReadHeaderAsync(file.Content, header, cancellationToken);
        if (file.Content.CanSeek)
            file.Content.Position = 0;

        var detected = DetectExtension(header.AsSpan(0, read));
        if (detected is null || (detected != extension && !(detected == ".jpg" && extension == ".jpeg")))
            throw new InvalidFileException($"'{file.FileName}' faylının məzmunu şəkil formatına uyğun deyil.");

        return detected;
    }

    internal static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(JpegSignature))
            return ".jpg";
        if (header.StartsWith(PngSignature))
            return ".png";
        if (header.Length >= 12
            && header[..4].SequenceEqual("RIFF"u8)
            && header.Slice(8, 4).SequenceEqual("WEBP"u8))
            return ".webp";
        return null;
    }

    private static async Task<int> ReadHeaderAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(total), cancellationToken);
            if (read == 0)
                break;
            total += read;
        }

        return total;
    }
}
