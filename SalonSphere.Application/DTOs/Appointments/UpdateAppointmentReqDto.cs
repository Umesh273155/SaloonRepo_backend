
using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs
{
    public class UpdateAppointmentReqDto
    {
        public int? CustomerId { get; set; }

        public string? CustomerName { get; set; }

        [EmailAddress]
        [StringLength(254)]
        public string? CustomerPhone { get; set; }
        public string? CustomerEmail { get; set; }

        [Range(1, int.MaxValue)]
        public int ServiceId { get; set; }

        [Range(1, int.MaxValue)]
        public int StaffId { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        public TimeSpan AppointmentTime { get; set; }

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal Amount { get; set; }

        public string? Notes { get; set; }
    }
}
