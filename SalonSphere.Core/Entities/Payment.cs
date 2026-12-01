


namespace SalonSphere.Core.Entities
{
    public class Payment
    {
        public int PaymentId { get; set; }

        public int SalonId { get; set; }

        public int AppointmentId { get; set; }

        public int? CustomerId { get; set; }

        public string InvoiceNumber { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string PaymentMethod { get; set; } = "Cash";

        public string Status { get; set; } = "Pending";

        public DateTime? PaymentDate { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        public Salon Salon { get; set; } = null!;

        public Appointment Appointment { get; set; } = null!;

        public Customer? Customer { get; set; }

        public ICollection<Refund> Refunds { get; set; }= new List<Refund>();
    }
}
