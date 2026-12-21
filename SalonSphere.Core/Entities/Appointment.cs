
namespace SalonSphere.Core.Entities
{
    public class Appointment
    {
        public int AppointmentId { get; set; }
        public string BookingId { get; set; } = string.Empty;

        public int SalonId { get; set; }

        // Customer Details
        public int? CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string? CustomerEmail { get; set; }
        public int ServiceId { get; set; }

        public int StaffId { get; set; }

        public DateTime AppointmentDate { get; set; }

        public TimeSpan AppointmentTime { get; set; }

        public decimal Amount { get; set; }
        public decimal OriginalAmount { get; set; }
        public decimal DiscountAmount { get; set; } = 0;
        public decimal FinalAmount { get; set; }
        public string Status { get; set; } = "Pending";

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public Salon Salon { get; set; } = null!;

        public Customer? Customer { get; set; }

        public Service Service { get; set; } = null!;

        public Staff Staff { get; set; } = null!;
    }
}
