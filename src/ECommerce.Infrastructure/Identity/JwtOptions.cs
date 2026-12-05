using System.ComponentModel.DataAnnotations;

namespace ECommerce.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>HMAC-SHA256 signing key. Secret: user-secrets locally, environment variable on servers.</summary>
    [Required, MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters long.")]
    public string SigningKey { get; set; } = string.Empty;

    [Range(5, 24 * 60)]
    public int AccessTokenMinutes { get; set; } = 60;
}
