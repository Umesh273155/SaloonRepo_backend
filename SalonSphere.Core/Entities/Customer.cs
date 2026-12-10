



namespace SalonSphere.Core.Entities
{
    public class Customer
    {
        public int CustomerId { get; set; }

        public int SalonId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string Phone { get; set; } = string.Empty;

        public string CustomerType { get; set; } = "New";

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
        public bool IsMarketingConsent { get; set; } = true;

        public DateTime? MarketingConsentAt { get; set; } = DateTime.UtcNow;


        // Navigation Properties
        public Salon Salon { get; set; } = null!;// Iska matlab hai ki ek Customer kisi ek Salon se belong karta hai.

        public ICollection<Appointment> Appointments { get; set; }= new List<Appointment>();//Iska matlab hai ki ek Customer ki multiple Appointments ho sakti hain.
    }
}
