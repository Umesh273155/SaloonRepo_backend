

using SalonSphere.Application.DTOs.Offers;
using SalonSphere.Application.DTOs.Offers.SalonSphere.Application.DTOs;
using SalonSphere.Application.Helper;

namespace SalonSphere.Application.Interfaces
{
    public interface IOfferService
    {
        Task<ApiResponse<List<OfferResponseDto>>> GetAllAsync();

        Task<ApiResponse<OfferResponseDto>> GetByIdAsync(int offerId);

        Task<ApiResponse<OfferResponseDto>> CreateAsync(CreateOfferReqDto request);

        Task<ApiResponse<OfferResponseDto>> UpdateAsync(int offerId, UpdateOfferReqDto request);

        Task<ApiResponse<bool>> UpdateStatusAsync(int offerId, bool isActive);

        Task<ApiResponse<bool>> UpdatePublishStatusAsync(int offerId, bool isPublished);
        Task<ApiResponse<bool>> DeleteAsync(int offerId);

        Task<ApiResponse<OfferCampaignSummaryDto>> SendCampaignAsync(SendOfferCampaignReqDto request);

        Task<ApiResponse<List<OfferEmailLogResponseDto>>> GetCampaignHistoryAsync(int offerId);

    }

}
