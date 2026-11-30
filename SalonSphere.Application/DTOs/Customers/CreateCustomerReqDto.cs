using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Customers
{
    public class CreateCustomerReqDto
    {
        [Required]
        [StringLength(100)]
        public string CustomerName { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(150)]
        public string? Email { get; set; }

        [Required]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(New|Regular|VIP)$")]
        public string CustomerType { get; set; } = "New";

    }
}
