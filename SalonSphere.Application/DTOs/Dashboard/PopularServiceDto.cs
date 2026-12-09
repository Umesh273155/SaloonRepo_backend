
namespace SalonSphere.Application.DTOs.Dashboard
{
    public class PopularServiceDto
    {
        public int ServiceId { get; set; }

        public string ServiceName { get; set; } = string.Empty;

        public int AppointmentCount { get; set; }

        public decimal Percentage { get; set; }
    }
}
