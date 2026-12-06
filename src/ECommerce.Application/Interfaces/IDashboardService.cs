using ECommerce.Application.Dtos.Dashboard;

namespace ECommerce.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(CancellationToken cancellationToken);
}
