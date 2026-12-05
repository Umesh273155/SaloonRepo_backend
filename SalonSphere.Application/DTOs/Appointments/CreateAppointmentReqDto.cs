

using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs
{
    public class CreateAppointmentReqDto
    {
        public int? CustomerId { get; set; }

        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? CustomerEmail { get; set; }

        [StringLength(50)]
        public string? CouponCode { get; set; }

        [Range(1, int.MaxValue)]
        public int ServiceId { get; set; }

        // Null means Any Available Stylist
        public int? StaffId { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        public TimeSpan AppointmentTime { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal Amount { get; set; }

        public string? Notes { get; set; }
    }
}
