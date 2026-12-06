using ECommerce.Application.Dtos.Dashboard;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers.Admin;

[Route("api/admin/dashboard")]
[Tags("Admin: Dashboard")]
public sealed class AdminDashboardController(IDashboardService dashboard) : AdminControllerBase
{
    [HttpGet]
    public Task<DashboardDto> Get(CancellationToken cancellationToken) => dashboard.GetAsync(cancellationToken);
}
