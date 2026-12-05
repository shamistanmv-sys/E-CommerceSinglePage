using System.Security.Claims;
using ECommerce.Application.Common.Exceptions;

namespace ECommerce.Api.Infrastructure;

internal static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var id)
            ? id
            : throw new AuthenticationFailedException("Token etibarsızdır.");
}
