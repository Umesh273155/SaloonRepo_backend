
namespace SalonSphere.Core.Entities
{
    public class Coupon
    {
        public int CouponId { get; set; }
        public int SalonId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        // Percentage or Fixed
        public string DiscountType { get; set; } = "Percentage";
        public decimal DiscountValue { get; set; }
        public decimal MinimumBookingAmount { get; set; } = 0;

        // Applicable only for Percentage discounts
        public decimal? MaximumDiscount { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime ExpiryDate { get; set; }

        // Null means unlimited usage
        public int? UsageLimit { get; set; }

        // Maximum uses allowed per customer
        public int PerCustomerLimit { get; set; } = 1;

        // AllCustomers or NewCustomersOnly
        public string Eligibility { get; set; } = "AllCustomers";

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        public Salon Salon { get; set; } = null!;

        public ICollection<CouponUsage> CouponUsages { get; set; } = new List<CouponUsage>();
    }
}
