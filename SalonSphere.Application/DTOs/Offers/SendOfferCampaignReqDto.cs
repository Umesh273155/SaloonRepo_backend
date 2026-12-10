

using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Offers
{
    public class SendOfferCampaignReqDto
    {
        [Range(1, int.MaxValue)]
        public int OfferId { get; set; }
    }
}
