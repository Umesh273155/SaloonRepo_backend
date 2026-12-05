
namespace SalonSphere.Core.Entities
{
    public class CouponUsage
    {
        public int CouponUsageId { get; set; }
        public int CouponId { get; set; }
        public int AppointmentId { get; set; }
        public int? CustomerId { get; set; }

        // Customer identity snapshot for usage tracking
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }
        public string CouponCode { get; set; } = string.Empty;
        public decimal OriginalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public DateTime UsedAt { get; set; } = DateTime.UtcNow;
        // Navigation Properties
        public Coupon Coupon { get; set; } = null!;
        public Appointment Appointment { get; set; } = null!;
    }
}
