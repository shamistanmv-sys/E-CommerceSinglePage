using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers.Admin;

/// <summary>
/// Base for every administration controller. Authorization is enforced here, on the server,
/// regardless of what the frontend shows or hides.
/// </summary>
[ApiController]
[Authorize(Policy = global::ECommerce.Infrastructure.DependencyInjection.AdminPolicy)]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public abstract class AdminControllerBase : ControllerBase
{
    /// <summary>Upper bound for multipart image uploads (several files of max. 5 MB each).</summary>
    protected const long MaxUploadRequestBytes = 60L * 1024 * 1024;
}
