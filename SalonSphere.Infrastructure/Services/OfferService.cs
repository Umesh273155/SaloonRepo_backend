using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SalonSphere.Application.DTOs.Offers;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.Security.Claims;

namespace SalonSphere.Infrastructure.Services
{
    public class OfferService : IOfferService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public OfferService(ApplicationDbContext context,IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }


        // Get logged-in user's SalonId
        private async Task<int> GetSalonIdAsync()
        {
            var userIdValue = _httpContextAccessor.HttpContext?
                .User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                throw new UnauthorizedAccessException("Invalid user.");

            var salonId = await _context.Users
                .Where(u => u.UserId == userId)
                .Select(u => u.SalonId)
                .FirstOrDefaultAsync();

            if (salonId == null || salonId <= 0)
                throw new UnauthorizedAccessException("Salon not found for logged-in user.");

            return salonId.Value;
        }

        // Common failure response
        private static ApiResponse<T> Failure<T>(string message)
        {
            return new ApiResponse<T>
            {
                Success = false,
                Message = message,
                Data = default
            };
        }

        // Map Entity to Response DTO
        private static OfferResponseDto MapToResponse(Offer offer)
        {
            return new OfferResponseDto
            {
                OfferId = offer.OfferId,
                SalonId = offer.SalonId,
                Title = offer.Title,
                Description = offer.Description,
                DiscountType = offer.DiscountType,
                DiscountValue = offer.DiscountValue,
                StartDate = offer.StartDate,
                ExpiryDate = offer.ExpiryDate,
                IsActive = offer.IsActive,
                IsPublished = offer.IsPublished,
                CreatedAt = offer.CreatedAt,
                UpdatedAt = offer.UpdatedAt
            };
        }

        // Validate offer request
        private static string? ValidateOffer(string title,string description,string discountType,decimal discountValue,DateTime startDate,DateTime expiryDate)
        {
            if (string.IsNullOrWhiteSpace(title))
                return "Offer title is required.";

            if (title.Trim().Length > 150)
                return "Offer title cannot exceed 150 characters.";

            if (string.IsNullOrWhiteSpace(description))
                return "Offer description is required.";

            if (description.Trim().Length > 1000)
                return "Description cannot exceed 1000 characters.";

            if (discountType != "Percentage" && discountType != "Fixed")
                return "Discount type must be Percentage or Fixed.";

            if (discountValue <= 0)
                return "Discount value must be greater than zero.";

            if (discountType == "Percentage" && discountValue > 100)
                return "Percentage discount cannot exceed 100%.";

            if (expiryDate <= startDate)
                return "Expiry date must be later than start date.";

            return null;
        }

        public async Task<ApiResponse<bool>> DeleteAsync(int offerId)
        {
            try
            {
                // Get logged-in user's SalonId
                var salonId = await GetSalonIdAsync();

                if (salonId <= 0)
                {
                    return Failure<bool>("Salon information not found.");
                }

                // Find offer belonging to the logged-in salon
                var offer = await _context.Offers
                    .FirstOrDefaultAsync(x =>
                        x.OfferId == offerId &&
                        x.SalonId == salonId);

                if (offer == null)
                {
                    return Failure<bool>("Offer not found.");
                }

                // Delete offer
                _context.Offers.Remove(offer);

                await _context.SaveChangesAsync();

                return new ApiResponse<bool>
                {
                    Success = true,
                    Message = "Offer deleted successfully.",
                    Data = true
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                return Failure<bool>(ex.Message);
            }
            catch (Exception)
            {
                return Failure<bool>("An error occurred while deleting the offer.");
            }
        }

        // GET ALL OFFERS
        public async Task<ApiResponse<List<OfferResponseDto>>> GetAllAsync()
        {
            try
            {
                int salonId = await GetSalonIdAsync();

                var offers = await _context.Offers
                    .AsNoTracking()
                    .Where(o => o.SalonId == salonId)
                    .OrderByDescending(o => o.CreatedAt)
                    .ToListAsync();

                var result = offers.Select(MapToResponse).ToList();

                return new ApiResponse<List<OfferResponseDto>>
                {
                    Success = true,
                    Message = "Offers retrieved successfully.",
                    Data = result
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                return Failure<List<OfferResponseDto>>(ex.Message);
            }
            catch (Exception)
            {
                return Failure<List<OfferResponseDto>>("Unable to retrieve offers.");
            }
        }

        // GET OFFER BY ID
        public async Task<ApiResponse<OfferResponseDto>> GetByIdAsync(int offerId)
        {
            try
            {
                int salonId = await GetSalonIdAsync();

                var offer = await _context.Offers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o => o.OfferId == offerId && o.SalonId == salonId);

                if (offer == null)
                    return Failure<OfferResponseDto>("Offer not found.");

                return new ApiResponse<OfferResponseDto>
                {
                    Success = true,
                    Message = "Offer retrieved successfully.",
                    Data = MapToResponse(offer)
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                return Failure<OfferResponseDto>(ex.Message);
            }
            catch (Exception)
            {
                return Failure<OfferResponseDto>("Unable to retrieve offer.");
            }
        }

        // CREATE OFFER
        public async Task<ApiResponse<OfferResponseDto>> CreateAsync(CreateOfferReqDto request)
        {
            try
            {
                int salonId = await GetSalonIdAsync();

                var validationError = ValidateOffer(
                    request.Title,
                    request.Description,
                    request.DiscountType,
                    request.DiscountValue,
                    request.StartDate,
                    request.ExpiryDate);

                if (validationError != null)
                    return Failure<OfferResponseDto>(validationError);

                var offer = new Offer
                {
                    SalonId = salonId,
                    Title = request.Title.Trim(),
                    Description = request.Description.Trim(),
                    DiscountType = request.DiscountType,
                    DiscountValue = request.DiscountValue,
                    StartDate = request.StartDate,
                    ExpiryDate = request.ExpiryDate,
                    IsActive = true,
                    IsPublished = false,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Offers.Add(offer);

                await _context.SaveChangesAsync();

                return new ApiResponse<OfferResponseDto>
                {
                    Success = true,
                    Message = "Offer created successfully.",
                    Data = MapToResponse(offer)
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                return Failure<OfferResponseDto>(ex.Message);
            }
            catch (Exception)
            {
                return Failure<OfferResponseDto>("Unable to create offer.");
            }
        }

        // UPDATE OFFER
        public async Task<ApiResponse<OfferResponseDto>> UpdateAsync(int offerId,UpdateOfferReqDto request)
        {
            try
            {
                int salonId = await GetSalonIdAsync();

                var offer = await _context.Offers
                    .FirstOrDefaultAsync(o => o.OfferId == offerId && o.SalonId == salonId);

                if (offer == null)
                    return Failure<OfferResponseDto>("Offer not found.");

                var validationError = ValidateOffer(
                    request.Title,
                    request.Description,
                    request.DiscountType,
                    request.DiscountValue,
                    request.StartDate,
                    request.ExpiryDate);

                if (validationError != null)
                    return Failure<OfferResponseDto>(validationError);

                offer.Title = request.Title.Trim();
                offer.Description = request.Description.Trim();
                offer.DiscountType = request.DiscountType;
                offer.DiscountValue = request.DiscountValue;
                offer.StartDate = request.StartDate;
                offer.ExpiryDate = request.ExpiryDate;
                offer.IsActive = request.IsActive;
                offer.UpdatedAt = DateTime.UtcNow;

                // Inactive offer should not remain published
                if (!offer.IsActive)
                    offer.IsPublished = false;

                await _context.SaveChangesAsync();

                return new ApiResponse<OfferResponseDto>
                {
                    Success = true,
                    Message = "Offer updated successfully.",
                    Data = MapToResponse(offer)
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                return Failure<OfferResponseDto>(ex.Message);
            }
            catch (Exception)
            {
                return Failure<OfferResponseDto>("Unable to update offer.");
            }
        }

        // ACTIVE / INACTIVE OFFER
        public async Task<ApiResponse<bool>> UpdateStatusAsync(int offerId,bool isActive)
        {
            try
            {
                int salonId = await GetSalonIdAsync();

                var offer = await _context.Offers
                    .FirstOrDefaultAsync(o => o.OfferId == offerId && o.SalonId == salonId);

                if (offer == null)
                    return Failure<bool>("Offer not found.");

                offer.IsActive = isActive;

                if (!isActive)
                    offer.IsPublished = false;

                offer.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return new ApiResponse<bool>
                {
                    Success = true,
                    Message = isActive ? "Offer activated successfully." : "Offer deactivated successfully.",
                    Data = true
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                return Failure<bool>(ex.Message);
            }
            catch (Exception)
            {
                return Failure<bool>("Unable to update offer status.");
            }
        }

        // PUBLISH / UNPUBLISH OFFER
        public async Task<ApiResponse<bool>> UpdatePublishStatusAsync(int offerId,bool isPublished)
        {
            try
            {
                int salonId = await GetSalonIdAsync();

                var offer = await _context.Offers
                    .FirstOrDefaultAsync(o => o.OfferId == offerId && o.SalonId == salonId);

                if (offer == null)
                    return Failure<bool>("Offer not found.");

                if (isPublished && !offer.IsActive)
                    return Failure<bool>("Inactive offer cannot be published.");

                if (isPublished && (offer.StartDate > DateTime.UtcNow || offer.ExpiryDate <= DateTime.UtcNow))
                {
                    return Failure<bool>("Offer cannot be published outside its validity period.");
                }

                offer.IsPublished = isPublished;
                offer.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return new ApiResponse<bool>
                {
                    Success = true,
                    Message = isPublished ? "Offer published successfully." : "Offer unpublished successfully.",
                    Data = true
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                return Failure<bool>(ex.Message);
            }
            catch (Exception)
            {
                return Failure<bool>("Unable to update offer publish status.");
            }
        }
    }
}