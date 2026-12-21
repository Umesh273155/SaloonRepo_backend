namespace SalonSphere.Application.DTOs.Appointments
{
    public class AppointmentResDto
    {
        public int AppointmentId { get; set; }
        public string BookingId { get; set; } = string.Empty;
        public int? CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string? CustomerEmail { get; set; }

        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;

        public int StaffId { get; set; }
        public string StaffName { get; set; } = string.Empty;

        public DateTime AppointmentDate { get; set; }
        public TimeSpan AppointmentTime { get; set; }

        public decimal Amount { get; set; }

        // Coupon and discount details
        public decimal OriginalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }

        public string? CouponCode { get; set; }
        public string? CouponDiscountType { get; set; }
        public decimal? CouponDiscountValue { get; set; }

        // Payment details
        public decimal AmountPaid { get; set; }
        public decimal BalanceDue { get; set; }

        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}