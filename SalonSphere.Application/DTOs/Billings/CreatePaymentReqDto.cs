
using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Billing
{
    public class CreatePaymentReqDto
    {
        [Required]
        public int AppointmentId { get; set; }

        [Range(0.01, 99999999, ErrorMessage = "Amount must be greater than zero.")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; } = "Cash";

        [Required]
        [RegularExpression("^(Pending|Paid|PartiallyPaid)$",ErrorMessage = "Status must be Pending, Paid or PartiallyPaid.")]
        public string Status { get; set; } = "Paid";

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
