

namespace SalonSphere.Core.Entities
{
    public class Refund
    {
        public int RefundId { get; set; }

        public int SalonId { get; set; }

        public int PaymentId { get; set; }

        public decimal RefundAmount { get; set; }

        public string? Reason { get; set; }

        public DateTime RefundDate { get; set; } = DateTime.UtcNow;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public Salon Salon { get; set; } = null!;

        public Payment Payment { get; set; } = null!;
    }
}
