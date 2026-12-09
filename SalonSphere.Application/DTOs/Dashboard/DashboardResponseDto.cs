
namespace SalonSphere.Application.DTOs.Dashboard
{
    public class DashboardResponseDto
    {
        public DashboardSummaryDto Summary { get; set; } = new();

        public List<RevenueChartDto> Revenue { get; set; } = new();

        public List<PopularServiceDto> PopularServices { get; set; } = new();

        public List<RecentAppointmentDto> RecentAppointments { get; set; } = new();
    }
}
