
namespace SalonSphere.Core.Entities
{
    public class Offer
    {
        public int OfferId { get; set; }

        public int SalonId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // Percentage or Fixed
        public string DiscountType { get; set; } = "Percentage";

        public decimal DiscountValue { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime ExpiryDate { get; set; }

        public bool IsActive { get; set; } = true;

        // Draft = false, Published = true
        public bool IsPublished { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Property
        public Salon Salon { get; set; } = null!;
    }
}
