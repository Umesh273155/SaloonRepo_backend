

using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs
{
    public class UpdateAppointmentStatusReqDto
    {
        [Required]
        public string Status { get; set; } = string.Empty;
    }
}
