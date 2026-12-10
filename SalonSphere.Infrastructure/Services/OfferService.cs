using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SalonSphere.Application.DTOs.Offers;
using SalonSphere.Application.DTOs.Offers.SalonSphere.Application.DTOs;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.Net;
using System.Security.Claims;

namespace SalonSphere.Infrastructure.Services
{
    public class OfferService : IOfferService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IEmailService _emailService;
        private readonly SalonSettings _salonSettings;

        public OfferService(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor, IEmailService emailService, IOptions<SalonSettings> salonSettings)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _emailService = emailService;
            _salonSettings = salonSettings.Value;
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
        private static string? ValidateOffer(string title, string description, string discountType, decimal discountValue, DateTime startDate, DateTime expiryDate)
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
        public async Task<ApiResponse<OfferResponseDto>> UpdateAsync(int offerId, UpdateOfferReqDto request)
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
        public async Task<ApiResponse<bool>> UpdateStatusAsync(int offerId, bool isActive)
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
        public async Task<ApiResponse<bool>> UpdatePublishStatusAsync(int offerId, bool isPublished)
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

        public async Task<ApiResponse<OfferCampaignSummaryDto>> SendCampaignAsync(SendOfferCampaignReqDto request)
        {
            try
            {
                var salonId = await GetSalonIdAsync();

                if (salonId <= 0)
                {
                    return Failure<OfferCampaignSummaryDto>("Salon information not found.");
                }

                // 1. Verify offer belongs to logged-in salon
                var offer = await _context.Offers
                    .FirstOrDefaultAsync(x => x.OfferId == request.OfferId && x.SalonId == salonId);

                if (offer == null)
                {
                    return Failure<OfferCampaignSummaryDto>("Offer not found.");
                }

                // 2. Validate offer status and validity
                var today = DateTime.UtcNow.Date;

                if (!offer.IsActive)
                {
                    return Failure<OfferCampaignSummaryDto>("Inactive offer cannot be sent through email.");
                }

                if (!offer.IsPublished)
                {
                    return Failure<OfferCampaignSummaryDto>("Please publish the offer before sending an email campaign.");
                }

                if (offer.StartDate.Date > today || offer.ExpiryDate.Date < today)
                {
                    return Failure<OfferCampaignSummaryDto>("This offer is not currently valid.");
                }

                // 3. Get active customers of this salon
                var activeCustomers = await _context.Customers
                    .Where(x =>
                        x.SalonId == salonId &&
                        x.IsActive)
                    .ToListAsync();

                // 4. Filter eligible customers
                var eligibleCustomers = activeCustomers
                    .Where(x =>
                        x.IsMarketingConsent &&
                        !string.IsNullOrWhiteSpace(x.Email))
                    .ToList();

                // 5. Get previous email logs for this offer
                var existingLogs = await _context.OfferEmailLogs
                    .Where(x =>
                        x.SalonId == salonId &&
                        x.OfferId == offer.OfferId)
                    .ToListAsync();

                var logsByCustomer = existingLogs
                    .ToDictionary(x => x.CustomerId);

                int sentCount = 0;
                int failedCount = 0;
                int skippedCount = activeCustomers.Count - eligibleCustomers.Count;

                // 6. Send email to each eligible customer
                foreach (var customer in eligibleCustomers)
                {
                    OfferEmailLog emailLog;

                    if (logsByCustomer.TryGetValue(
                        customer.CustomerId, out var existingLog))
                    {
                        // Do not send duplicate successful emails
                        if (existingLog.Status == "Sent")
                        {
                            skippedCount++;
                            continue;
                        }

                        // Retry previously failed/pending email
                        emailLog = existingLog;
                        emailLog.Status = "Pending";
                        emailLog.ErrorMessage = null;
                        emailLog.SentAt = null;
                    }
                    else
                    {
                        emailLog = new OfferEmailLog
                        {
                            SalonId = salonId,
                            OfferId = offer.OfferId,
                            CustomerId = customer.CustomerId,
                            Email = customer.Email!,
                            Status = "Pending",
                            CreatedAt = DateTime.UtcNow
                        };

                        _context.OfferEmailLogs.Add(emailLog);
                        logsByCustomer.Add(customer.CustomerId, emailLog);
                    }

                    // Save Pending status before sending
                    await _context.SaveChangesAsync();

                    try
                    {

                        var salonname = WebUtility.HtmlEncode(_salonSettings.SalonName);
                        var salonsortname = WebUtility.HtmlEncode(_salonSettings.ShortSalonName);
                        var supportPhone = WebUtility.HtmlEncode(_salonSettings.SupportPhone);
                        var supportemail = WebUtility.HtmlEncode(_salonSettings.SupportEmail);
                        var salonaddress = WebUtility.HtmlEncode(_salonSettings.Address);

                        var subject = $"{_salonSettings.ShortSalonName} | Special Offer: {offer.Title}";

                        var customerName = WebUtility.HtmlEncode(customer.CustomerName);
                        var title = WebUtility.HtmlEncode(offer.Title);
                        var description = WebUtility.HtmlEncode(offer.Description);

                        var discount = offer.DiscountType == "Percentage"
                            ? $"{offer.DiscountValue:0.##}% OFF"
                            : $"₹{offer.DiscountValue:0.##} OFF";

                        var discountDisplay = WebUtility.HtmlEncode(discount);

                        var htmlMessage = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>{title}</title>
</head>

<body style='margin:0;padding:0;background-color:#f4f5f7;
             font-family:Arial,Helvetica,sans-serif;'>

    <table width='100%' cellpadding='0' cellspacing='0'
           border='0' style='background-color:#f4f5f7;padding:30px 10px;'>

        <tr>
            <td align='center'>

                <table width='600' cellpadding='0' cellspacing='0'
                       border='0'
                       style='max-width:600px;width:100%;
                              background:#ffffff;border-radius:12px;
                              overflow:hidden;'>

                    <!-- Salon Header -->
                    <tr>
                        <td align='center'
                            style='background:#172943;padding:30px 20px;'>

                            <h1 style='margin:0;color:#d5b477;
                                       font-size:27px;letter-spacing:1px;'>
                                {salonsortname}
                            </h1>

                            <p style='margin:8px 0 0;color:#ffffff;
                                      font-size:13px;letter-spacing:1px;'>
                                {salonname}
                            </p>

                        </td>
                    </tr>

                    <!-- Gold Divider -->
                    <tr>
                        <td style='height:5px;background:#c5a36a;'></td>
                    </tr>

                    <!-- Main Content -->
                    <tr>
                        <td style='padding:35px 30px;'>

                            <p style='margin:0 0 18px;color:#555555;
                                      font-size:15px;'>
                                Hello <strong>{customerName}</strong>,
                            </p>

                            <h2 style='margin:0 0 12px;color:#172943;
                                       font-size:25px;text-align:center;'>
                                A Special Treat Just for You!
                            </h2>

                            <p style='color:#666666;font-size:14px;
                                      line-height:24px;text-align:center;
                                      margin:0 0 25px;'>
                                We are delighted to bring you an exclusive
                                offer. Enjoy your favourite salon services
                                at a special discounted price.
                            </p>

                            <!-- Offer Card -->
                            <table width='100%' cellpadding='0' cellspacing='0'
                                   border='0'
                                   style='background:#faf7f0;
                                          border:1px solid #eadfc9;
                                          border-radius:10px;'>

                                <tr>
                                    <td align='center' style='padding:28px 20px;'>

                                        <p style='margin:0 0 10px;
                                                  color:#9a783d;
                                                  font-size:12px;
                                                  font-weight:bold;
                                                  letter-spacing:2px;'>
                                            EXCLUSIVE OFFER
                                        </p>

                                        <h2 style='margin:0 0 12px;
                                                   color:#172943;
                                                   font-size:24px;'>
                                            {title}
                                        </h2>

                                        <p style='margin:0 0 22px;
                                                  color:#666666;
                                                  font-size:14px;
                                                  line-height:23px;'>
                                            {description}
                                        </p>

                                        <div style='display:inline-block;
                                                    background:#172943;
                                                    padding:15px 30px;
                                                    border-radius:8px;'>

                                            <h1 style='margin:0;
                                                       color:#e2c48d;
                                                       font-size:30px;'>
                                                {discountDisplay}
                                            </h1>

                                        </div>

                                    </td>
                                </tr>

                            </table>

                            <!-- Validity -->
                            <table width='100%' cellpadding='0' cellspacing='0'
                                   border='0' style='margin-top:22px;'>

                                <tr>
                                    <td width='50%' align='center'
                                        style='padding:12px 5px;
                                               border-right:1px solid #eeeeee;'>

                                        <p style='margin:0 0 6px;
                                                  color:#888888;font-size:12px;'>
                                            VALID FROM
                                        </p>

                                        <strong style='color:#172943;
                                                       font-size:14px;'>
                                            {offer.StartDate:dd MMM yyyy}
                                        </strong>

                                    </td>

                                    <td width='50%' align='center'
                                        style='padding:12px 5px;'>

                                        <p style='margin:0 0 6px;
                                                  color:#888888;font-size:12px;'>
                                            VALID UNTIL
                                        </p>

                                        <strong style='color:#172943;
                                                       font-size:14px;'>
                                            {offer.ExpiryDate:dd MMM yyyy}
                                        </strong>

                                    </td>
                                </tr>

                            </table>

                            <p style='margin:25px 0 0;color:#555555;
                                      font-size:14px;line-height:23px;
                                      text-align:center;'>
                                Visit us and let our experts take care of you.
                                We look forward to welcoming you!
                            </p>

                        </td>
                    </tr>

                    <!-- Contact Information -->
                    <tr>
                        <td style='background:#172943;padding:28px 25px;'>

                            <h3 style='margin:0 0 18px;color:#e2c48d;
                                       font-size:18px;text-align:center;'>
                                Get in Touch
                            </h3>

                            <p style='margin:8px 0;color:#ffffff;
                                      font-size:13px;line-height:21px;
                                      text-align:center;'>
                                <strong>Salon:</strong> {salonname}
                            </p>

                            <p style='margin:8px 0;color:#ffffff;
                                      font-size:13px;line-height:21px;
                                      text-align:center;'>
                                <strong>Phone:</strong> {supportPhone}
                            </p>

                            <p style='margin:8px 0;color:#ffffff;
                                      font-size:13px;line-height:21px;
                                      text-align:center;'>
                                <strong>Email:</strong> {supportemail}
                            </p>

                            <p style='margin:8px 0;color:#ffffff;
                                      font-size:13px;line-height:21px;
                                      text-align:center;'>
                                <strong>Address:</strong><br/>
                                {salonaddress}
                            </p>

                        </td>
                    </tr>

                    <!-- Footer -->
                    <tr>
                        <td align='center'
                            style='background:#101e32;padding:18px 15px;'>

                            <p style='margin:0;color:#c5a36a;
                                      font-size:13px;font-weight:bold;'>
                                Thank You for Choosing {salonsortname}!
                            </p>

                            <p style='margin:8px 0 0;color:#b8c0cc;
                                      font-size:11px;line-height:18px;'>
                                This email was sent to you because you are
                                a customer of {salonname}.
                            </p>

                            <p style='margin:8px 0 0;color:#8995a5;
                                      font-size:10px;'>
                                © {DateTime.UtcNow.Year} {salonname}.
                                All Rights Reserved.
                            </p>

                        </td>
                    </tr>

                </table>

            </td>
        </tr>

    </table>

</body>
</html>";


                        await _emailService.SendEmailAsync(customer.Email!, subject, htmlMessage);

                        emailLog.Status = "Sent";
                        emailLog.SentAt = DateTime.UtcNow;
                        emailLog.ErrorMessage = null;

                        sentCount++;
                    }
                    catch (Exception ex)
                    {
                        emailLog.Status = "Failed";

                        emailLog.ErrorMessage = ex.Message.Length > 2000
                            ? ex.Message.Substring(0, 2000)
                            : ex.Message;

                        failedCount++;
                    }

                    await _context.SaveChangesAsync();
                }

                // 7. Campaign summary
                var summary = new OfferCampaignSummaryDto
                {
                    OfferId = offer.OfferId,
                    OfferTitle = offer.Title,
                    TotalEligibleCustomers = eligibleCustomers.Count,
                    SentCount = sentCount,
                    FailedCount = failedCount,
                    SkippedCount = skippedCount,
                    Message = $"{sentCount} emails sent, " +
                              $"{failedCount} failed and " +
                              $"{skippedCount} skipped."
                };

                return new ApiResponse<OfferCampaignSummaryDto>
                {
                    Success = true,
                    Message = "Offer campaign processed successfully.",
                    Data = summary
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                return Failure<OfferCampaignSummaryDto>(ex.Message);
            }
            catch (Exception)
            {
                return Failure<OfferCampaignSummaryDto>("An error occurred while processing the offer email campaign.");
            }
        }
        // GET OFFER EMAIL CAMPAIGN HISTORY
        public async Task<ApiResponse<List<OfferEmailLogResponseDto>>>GetCampaignHistoryAsync(int offerId)
        {
            try
            {
                var salonId = await GetSalonIdAsync();

                if (salonId <= 0)
                {
                    return Failure<List<OfferEmailLogResponseDto>>("Salon information not found.");
                }

                // Verify offer belongs to logged-in salon
                var offerExists = await _context.Offers
                    .AnyAsync(x =>
                        x.OfferId == offerId &&
                        x.SalonId == salonId);

                if (!offerExists)
                {
                    return Failure<List<OfferEmailLogResponseDto>>("Offer not found.");
                }

                // Fetch campaign email history
                var logs = await _context.OfferEmailLogs
                    .Where(x =>
                        x.OfferId == offerId &&
                        x.SalonId == salonId)
                    .OrderByDescending(x => x.CreatedAt)
                    .Select(x => new OfferEmailLogResponseDto
                    {
                        OfferEmailLogId = x.OfferEmailLogId,
                        OfferId = x.OfferId,
                        CustomerId = x.CustomerId,
                        CustomerName = x.Customer.CustomerName,
                        Email = x.Email,
                        Status = x.Status,
                        SentAt = x.SentAt,
                        ErrorMessage = x.ErrorMessage,
                        CreatedAt = x.CreatedAt
                    })
                    .ToListAsync();

                return new ApiResponse<List<OfferEmailLogResponseDto>>
                {
                    Success = true,
                    Message = "Campaign history fetched successfully.",
                    Data = logs
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                return Failure<List<OfferEmailLogResponseDto>>(ex.Message);
            }
            catch (Exception)
            {
                return Failure<List<OfferEmailLogResponseDto>>("An error occurred while fetching campaign history.");
            }
        }
    }
}