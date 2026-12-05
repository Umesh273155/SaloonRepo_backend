
namespace SalonSphere.Application.DTOs.Coupons
{
    public class CouponResponseDto
    {
        public int CouponId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string DiscountType { get; set; } = string.Empty;
        public decimal DiscountValue { get; set; }
        public decimal MinimumBookingAmount { get; set; }
        public decimal? MaximumDiscount { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        public int? UsageLimit { get; set; }
        public int PerCustomerLimit { get; set; }
        public string Eligibility { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int TotalUsed { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
