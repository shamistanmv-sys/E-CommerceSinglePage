using ECommerce.Application.Common.Exceptions;

namespace ECommerce.Application.Common;

internal static class SlugService
{
    /// <summary>
    /// Resolves the slug to store: an explicitly requested slug must be free (otherwise a validation error),
    /// a generated slug gets a numeric suffix until it is unique.
    /// </summary>
    public static async Task<string> ResolveAsync(
        string? requestedSlug,
        string name,
        int maxLength,
        Func<string, Task<bool>> isTaken)
    {
        if (!string.IsNullOrWhiteSpace(requestedSlug))
        {
            var slug = requestedSlug.Trim();
            if (await isTaken(slug))
                throw new RequestValidationException("slug", "Bu slug artıq istifadə olunur.");
            return slug;
        }

        var baseSlug = SlugGenerator.Generate(name, maxLength - 6);
        if (string.IsNullOrEmpty(baseSlug))
            baseSlug = "item";

        var candidate = baseSlug;
        for (var suffix = 2; await isTaken(candidate); suffix++)
            candidate = $"{baseSlug}-{suffix}";

        return candidate;
    }
}
