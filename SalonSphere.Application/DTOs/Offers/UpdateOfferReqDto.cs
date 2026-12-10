

using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Offers
{
    public class UpdateOfferReqDto
    {
        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(Percentage|Fixed)$")]
        public string DiscountType { get; set; } = "Percentage";

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal DiscountValue { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime ExpiryDate { get; set; }

        public bool IsActive { get; set; }
    }
}
