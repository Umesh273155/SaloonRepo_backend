
using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Billing
{
    public class RefundPaymentReqDto
    {
        [Range(0.01, 99999999)]
        public decimal RefundAmount { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }
    }
}
