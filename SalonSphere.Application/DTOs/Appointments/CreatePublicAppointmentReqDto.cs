
using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Appointments
{
    public class CreatePublicAppointmentReqDto
    {
        [Required]
        [StringLength(150)]
        public string CustomerName { get; set; } = string.Empty;

        [Required]
        [Phone]
        [StringLength(15)]
        public string CustomerPhone { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(254)]
        public string? CustomerEmail { get; set; }

        [Range(1, int.MaxValue)]
        public int ServiceId { get; set; }

        [StringLength(50)]
        public string? CouponCode { get; set; }
        public int? StaffId { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        public TimeSpan AppointmentTime { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
