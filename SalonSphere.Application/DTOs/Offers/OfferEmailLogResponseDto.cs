
namespace SalonSphere.Application.DTOs.Offers
{

    namespace SalonSphere.Application.DTOs
    {
        public class OfferEmailLogResponseDto
        {
            public int OfferEmailLogId { get; set; }

            public int OfferId { get; set; }

            public int CustomerId { get; set; }

            public string CustomerName { get; set; } = string.Empty;

            public string Email { get; set; } = string.Empty;

            public string Status { get; set; } = string.Empty;

            public DateTime? SentAt { get; set; }

            public string? ErrorMessage { get; set; }

            public DateTime CreatedAt { get; set; }
        }
    }

}
