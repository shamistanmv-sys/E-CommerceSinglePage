using ECommerce.Application.Common.Files;

namespace ECommerce.Api.Infrastructure;

internal static class FormFileExtensions
{
    /// <summary>Maps IFormFile to the transport-neutral <see cref="UploadedFile"/>. Callers dispose the streams.</summary>
    public static List<UploadedFile> ToUploadedFiles(this IEnumerable<IFormFile> files) =>
        files.Select(f => new UploadedFile(f.FileName, f.Length, f.OpenReadStream())).ToList();

    public static async ValueTask DisposeAllAsync(this IEnumerable<UploadedFile> files)
    {
        foreach (var file in files)
            await file.Content.DisposeAsync();
    }
}
