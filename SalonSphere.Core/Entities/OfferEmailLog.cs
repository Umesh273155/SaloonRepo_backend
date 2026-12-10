
namespace SalonSphere.Core.Entities
{
    public class OfferEmailLog
    {
        public int OfferEmailLogId { get; set; }

        public int SalonId { get; set; }

        public int OfferId { get; set; }

        public int CustomerId { get; set; }

        public string Email { get; set; } = string.Empty;

        // Pending, Sent, Failed
        public string Status { get; set; } = "Pending";

        public DateTime? SentAt { get; set; }

        public string? ErrorMessage { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public Salon Salon { get; set; } = null!;

        public Offer Offer { get; set; } = null!;

        public Customer Customer { get; set; } = null!;
    }
}

