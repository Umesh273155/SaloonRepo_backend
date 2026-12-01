
namespace SalonSphere.Application.DTOs.Billing
{
    public class BillingSummaryResDto
    {
        public decimal TotalRevenue { get; set; }

        public decimal TotalRefunds { get; set; }

        public decimal NetRevenue { get; set; }

        public decimal PendingAmount { get; set; }

        public int TotalPayments { get; set; }

        public int PaidPayments { get; set; }

        public int PendingPayments { get; set; }

        public int RefundedPayments { get; set; }
    }
}
