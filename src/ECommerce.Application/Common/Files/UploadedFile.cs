namespace ECommerce.Application.Common.Files;

/// <summary>Transport-neutral representation of an uploaded file (the API layer maps IFormFile to this).</summary>
public sealed record UploadedFile(string FileName, long Length, Stream Content);
