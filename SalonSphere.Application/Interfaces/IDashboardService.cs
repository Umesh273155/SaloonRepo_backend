using SalonSphere.Application.DTOs.Dashboard;
using SalonSphere.Application.Helper;

namespace SalonSphere.Application.Interfaces
{
    public interface IDashboardService
    {
        Task<ApiResponse<DashboardResponseDto>> GetDashboardAsync(string period);
    }
}
