
namespace SalonSphere.Application.DTOs.Coupons
{
    public class ValidateCouponResponseDto
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? CouponId { get; set; }
        public string? CouponCode { get; set; }
        public decimal OriginalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }
    }
}
