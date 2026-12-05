
using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Coupons
{
    public class CreateCouponRequestDto
    {
        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        [StringLength(300)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string DiscountType { get; set; } = "Percentage";

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal DiscountValue { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal MinimumBookingAmount { get; set; } = 0;

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal? MaximumDiscount { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime ExpiryDate { get; set; }

        [Range(1, int.MaxValue)]
        public int? UsageLimit { get; set; }

        [Range(1, int.MaxValue)]
        public int PerCustomerLimit { get; set; } = 1;

        [Required]
        public string Eligibility { get; set; } = "AllCustomers";

        public bool IsActive { get; set; } = true;
    }
}
