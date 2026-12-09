
namespace SalonSphere.Application.DTOs.Dashboard
{
    public class RecentAppointmentDto
    {
        public int AppointmentId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string ServiceName { get; set; } = string.Empty;

        public string StaffName { get; set; } = string.Empty;

        public DateTime AppointmentDate { get; set; }

        public TimeSpan AppointmentTime { get; set; }

        public decimal Amount { get; set; }

        public string Status { get; set; } = string.Empty;
    }
}
