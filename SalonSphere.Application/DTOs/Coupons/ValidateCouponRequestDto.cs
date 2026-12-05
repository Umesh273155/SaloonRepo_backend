
using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Coupons
{
    public class ValidateCouponRequestDto
    {
        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal BookingAmount { get; set; }
        public int? CustomerId { get; set; }
        [EmailAddress]
        [StringLength(254)]
        public string? CustomerEmail { get; set; }

        [StringLength(15)]
        public string? CustomerPhone { get; set; }
    }
}
