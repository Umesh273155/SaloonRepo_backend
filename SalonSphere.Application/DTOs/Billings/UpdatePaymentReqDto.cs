


using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Billing
{
    public class UpdatePaymentReqDto
    {
        [Range(0.01, 99999999)]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; } = "Cash";

        [Required]
        [RegularExpression("^(Pending|Paid|PartiallyPaid)$",ErrorMessage = "Status must be Pending, Paid or PartiallyPaid.")]
        public string Status { get; set; } = "Pending";

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
