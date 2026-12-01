

namespace SalonSphere.Application.DTOs.Billing
{
    public class PaymentResDto
    {
        public int PaymentId { get; set; }

        public int AppointmentId { get; set; }

        public int? CustomerId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string CustomerPhone { get; set; } = string.Empty;

        public string ServiceName { get; set; } = string.Empty;

        public string InvoiceNumber { get; set; } = string.Empty;

        public decimal Amount { get; set; }   // Individual transaction amount
                                             
        public decimal AppointmentAmount { get; set; } // Original appointment booking amount

        public decimal TotalPaid { get; set; }// Total amount received against appointment

        public decimal TotalRefunded { get; set; }

        public decimal NetAmount { get; set; } // Net amount received against this transaction
                                             
        public decimal OutstandingAmount { get; set; }  // Remaining appointment balance
        public string PaymentMethod { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public DateTime? PaymentDate { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
