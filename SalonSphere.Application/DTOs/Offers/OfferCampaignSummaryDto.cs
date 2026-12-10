
namespace SalonSphere.Application.DTOs.Offers
{
    public class OfferCampaignSummaryDto
    {
        public int OfferId { get; set; }

        public string OfferTitle { get; set; } = string.Empty;

        public int TotalEligibleCustomers { get; set; }

        public int SentCount { get; set; }

        public int FailedCount { get; set; }

        public int SkippedCount { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
