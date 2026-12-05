

using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SalonSphere.Application.DTOs.Coupons;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.Security.Claims;

namespace SalonSphere.Infrastructure.Services
{
    public class CouponService : ICouponService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;

        public CouponService(ApplicationDbContext context,IHttpContextAccessor httpContextAccessor,IConfiguration configuration)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
        }

        // GET LOGGED-IN USER SALON ID
        private async Task<int> GetSalonIdAsync()
        {
            var userId = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userId, out int id))
                throw new UnauthorizedAccessException("Invalid user.");

            var salonId = await _context.Users
                .Where(u => u.UserId == id)
                .Select(u => u.SalonId)
                .FirstOrDefaultAsync();

            if (!salonId.HasValue)
                throw new UnauthorizedAccessException("Salon not found.");

            return salonId.Value;
        }

        // GET PUBLIC SALON ID
        private bool TryGetPublicSalonId(out int salonId)
        {
            return int.TryParse(_configuration["SalonSettings:SalonId"],out salonId) && salonId > 0;
        }

        // GET ALL COUPONS
        public async Task<ApiResponse<List<CouponResponseDto>>> GetAllAsync()
        {
            int salonId = await GetSalonIdAsync();

            var coupons = await _context.Coupons
                .AsNoTracking()
                .Include(c => c.CouponUsages)
                .Where(c => c.SalonId == salonId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            var result = coupons.Select(MapCoupon).ToList();

            return new ApiResponse<List<CouponResponseDto>>
            {
                Success = true,
                Message = "Coupons retrieved successfully.",
                Data = result
            };
        }


        // GET COUPON BY ID
        public async Task<ApiResponse<CouponResponseDto?>> GetByIdAsync(int id)
        {
            int salonId = await GetSalonIdAsync();

            var coupon = await _context.Coupons
                .AsNoTracking()
                .Include(c => c.CouponUsages)
                .FirstOrDefaultAsync(c => c.CouponId == id && c.SalonId == salonId);

            if (coupon == null)
            {
                return new ApiResponse<CouponResponseDto?>
                {
                    Success = false,
                    Message = "Coupon not found.",
                    Data = null
                };
            }

            return new ApiResponse<CouponResponseDto?>
            {
                Success = true,
                Message = "Coupon retrieved successfully.",
                Data = MapCoupon(coupon)
            };
        }


        // CREATE COUPON
        public async Task<ApiResponse<CouponResponseDto>> CreateAsync(CreateCouponRequestDto request)
        {
            int salonId = await GetSalonIdAsync();

            string code = NormalizeCode(request.Code);

            string? validationError = ValidateCouponDefinition(request.DiscountType,request.DiscountValue,request.MaximumDiscount,request.StartDate,request.ExpiryDate,request.PerCustomerLimit,request.Eligibility);

            if (validationError != null)
                return Failure<CouponResponseDto>(validationError);

            bool exists = await _context.Coupons.AnyAsync(c => c.SalonId == salonId && c.Code.ToUpper() == code);

            if (exists)
                return Failure<CouponResponseDto>("Coupon code already exists.");

            var coupon = new Coupon
            {
                SalonId = salonId,
                Code = code,
                Description = request.Description.Trim(),
                DiscountType = request.DiscountType.Trim(),
                DiscountValue = request.DiscountValue,
                MinimumBookingAmount = request.MinimumBookingAmount,
                MaximumDiscount = request.MaximumDiscount,
                StartDate = request.StartDate,
                ExpiryDate = request.ExpiryDate,
                UsageLimit = request.UsageLimit,
                PerCustomerLimit = request.PerCustomerLimit,
                Eligibility = request.Eligibility.Trim(),
                IsActive = request.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.Coupons.Add(coupon);
            await _context.SaveChangesAsync();

            return new ApiResponse<CouponResponseDto>
            {
                Success = true,
                Message = "Coupon created successfully.",
                Data = MapCoupon(coupon)
            };
        }

        // UPDATE COUPON
        public async Task<ApiResponse<CouponResponseDto?>> UpdateAsync(int id,UpdateCouponRequestDto request)
        {
            int salonId = await GetSalonIdAsync();

            var coupon = await _context.Coupons
                .Include(c => c.CouponUsages)
                .FirstOrDefaultAsync(c => c.CouponId == id && c.SalonId == salonId);

            if (coupon == null)
            {
                return new ApiResponse<CouponResponseDto?>
                {
                    Success = false,
                    Message = "Coupon not found.",
                    Data = null
                };
            }

            string code = NormalizeCode(request.Code);

            string? validationError = ValidateCouponDefinition(
                request.DiscountType,
                request.DiscountValue,
                request.MaximumDiscount,
                request.StartDate,
                request.ExpiryDate,
                request.PerCustomerLimit,
                request.Eligibility);

            if (validationError != null)
                return Failure<CouponResponseDto?>(validationError);

            bool duplicate = await _context.Coupons.AnyAsync(c =>  c.SalonId == salonId && c.CouponId != id && c.Code.ToUpper() == code);

            if (duplicate)
                return Failure<CouponResponseDto?>("Coupon code already exists.");

            coupon.Code = code;
            coupon.Description = request.Description.Trim();
            coupon.DiscountType = request.DiscountType.Trim();
            coupon.DiscountValue = request.DiscountValue;
            coupon.MinimumBookingAmount = request.MinimumBookingAmount;
            coupon.MaximumDiscount = request.MaximumDiscount;
            coupon.StartDate = request.StartDate;
            coupon.ExpiryDate = request.ExpiryDate;
            coupon.UsageLimit = request.UsageLimit;
            coupon.PerCustomerLimit = request.PerCustomerLimit;
            coupon.Eligibility = request.Eligibility.Trim();
            coupon.IsActive = request.IsActive;
            coupon.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<CouponResponseDto?>
            {
                Success = true,
                Message = "Coupon updated successfully.",
                Data = MapCoupon(coupon)
            };
        }

        // UPDATE COUPON STATUS
        public async Task<ApiResponse<bool>> UpdateStatusAsync(int id,bool isActive)
        {
            int salonId = await GetSalonIdAsync();

            var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.CouponId == id && c.SalonId == salonId);

            if (coupon == null)
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Coupon not found.",
                    Data = false
                };
            }

            coupon.IsActive = isActive;
            coupon.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<bool>
            {
                Success = true,
                Message = isActive
                    ? "Coupon activated successfully."
                    : "Coupon deactivated successfully.",
                Data = true
            };
        }

        // GET PUBLIC ACTIVE COUPONS
        public async Task<ApiResponse<List<CouponResponseDto>>> GetActiveCouponsAsync()
        {
            if (!TryGetPublicSalonId(out int salonId))
            {
                return Failure<List<CouponResponseDto>>("Salon configuration is missing or invalid.");
            }

            DateTime now = DateTime.UtcNow;

            var coupons = await _context.Coupons
                .AsNoTracking()
                .Include(c => c.CouponUsages)
                .Where(c =>
                    c.SalonId == salonId &&
                    c.IsActive &&
                    c.StartDate <= now &&
                    c.ExpiryDate >= now &&
                    (!c.UsageLimit.HasValue || c.CouponUsages.Count < c.UsageLimit.Value))
                .OrderBy(c => c.ExpiryDate)
                .ToListAsync();

            return new ApiResponse<List<CouponResponseDto>>
            {
                Success = true,
                Message = "Active coupons retrieved successfully.",
                Data = coupons.Select(MapCoupon).ToList()
            };
        }

        // VALIDATE PUBLIC COUPON
        public async Task<ApiResponse<ValidateCouponResponseDto>> ValidateCouponAsync(ValidateCouponRequestDto request)
        {
            if (!TryGetPublicSalonId(out int salonId))
            {
                return Failure<ValidateCouponResponseDto>("Salon configuration is missing or invalid.");
            }

            var result = await ValidateCouponCoreAsync(request,salonId);

            return new ApiResponse<ValidateCouponResponseDto>
            {
                Success = result.IsValid,
                Message = result.Message,
                Data = result
            };
        }

        // APPLY COUPON AND RECORD USAGE
        // CALL THIS METHOD INSIDE APPOINTMENT TRANSACTION
        public async Task<ApiResponse<bool>> ApplyCouponToAppointmentAsync(
            int salonId,
            string couponCode,
            Appointment appointment)
        {
            var request = new ValidateCouponRequestDto
            {
                Code = couponCode,
                BookingAmount = appointment.OriginalAmount,
                CustomerId = appointment.CustomerId,
                CustomerEmail = appointment.CustomerEmail,
                CustomerPhone = appointment.CustomerPhone
            };

            var validation = await ValidateCouponCoreAsync(request, salonId);

            if (!validation.IsValid || !validation.CouponId.HasValue)
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = validation.Message,
                    Data = false
                };
            }

            var coupon = await _context.Coupons.FirstOrDefaultAsync(c =>
                c.CouponId == validation.CouponId.Value &&
                c.SalonId == salonId);

            if (coupon == null)
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Coupon not found.",
                    Data = false
                };
            }

            appointment.OriginalAmount = validation.OriginalAmount;
            appointment.DiscountAmount = validation.DiscountAmount;
            appointment.FinalAmount = validation.FinalAmount;
            appointment.Amount = validation.FinalAmount;

            _context.CouponUsages.Add(new CouponUsage
            {
                CouponId = coupon.CouponId,
                Appointment = appointment,
                CustomerId = appointment.CustomerId,
                CustomerEmail = appointment.CustomerEmail,
                CustomerPhone = appointment.CustomerPhone,
                CouponCode = coupon.Code,
                OriginalAmount = validation.OriginalAmount,
                DiscountAmount = validation.DiscountAmount,
                FinalAmount = validation.FinalAmount,
                UsedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return new ApiResponse<bool>
            {
                Success = true,
                Message = "Coupon applied successfully.",
                Data = true
            };
        }

        // COMMON COUPON VALIDATION
        private async Task<ValidateCouponResponseDto> ValidateCouponCoreAsync(ValidateCouponRequestDto request,int salonId)
        {
            string code = NormalizeCode(request.Code);

            if (string.IsNullOrWhiteSpace(code))
                return InvalidCoupon("Please enter a coupon code.");

            if (request.BookingAmount <= 0)
                return InvalidCoupon("Invalid booking amount.");

            var coupon = await _context.Coupons.FirstOrDefaultAsync(c =>
                c.SalonId == salonId &&
                c.Code.ToUpper() == code);

            if (coupon == null)
                return InvalidCoupon("Invalid coupon code.");

            if (!coupon.IsActive)
                return InvalidCoupon("This coupon is inactive.");

            DateTime now = DateTime.UtcNow;

            if (coupon.StartDate > now)
                return InvalidCoupon("This coupon is not active yet.");

            if (coupon.ExpiryDate < now)
                return InvalidCoupon("This coupon has expired.");

            if (request.BookingAmount < coupon.MinimumBookingAmount)
                return InvalidCoupon(
                    $"Minimum booking amount is {coupon.MinimumBookingAmount}.");

            int totalUses = await _context.CouponUsages
                .CountAsync(u => u.CouponId == coupon.CouponId);

            if (coupon.UsageLimit.HasValue &&
                totalUses >= coupon.UsageLimit.Value)
            {
                return InvalidCoupon("Coupon usage limit has been reached.");
            }

            // CUSTOMER USAGE CHECK
            var customerUsages = _context.CouponUsages.Where(u => u.CouponId == coupon.CouponId);

            if (request.CustomerId.HasValue)
            {
                customerUsages = customerUsages.Where(u => u.CustomerId == request.CustomerId.Value || (!string.IsNullOrWhiteSpace(request.CustomerEmail) && u.CustomerEmail == request.CustomerEmail.Trim()) || (!string.IsNullOrWhiteSpace(request.CustomerPhone) && u.CustomerPhone == request.CustomerPhone.Trim()));
            }
            else if (!string.IsNullOrWhiteSpace(request.CustomerEmail) || !string.IsNullOrWhiteSpace(request.CustomerPhone))
            {
                customerUsages = customerUsages.Where(u => (!string.IsNullOrWhiteSpace(request.CustomerEmail) && u.CustomerEmail == request.CustomerEmail.Trim()) || (!string.IsNullOrWhiteSpace(request.CustomerPhone) && u.CustomerPhone == request.CustomerPhone.Trim()));
            }

            int customerUseCount = await customerUsages.CountAsync();

            if (customerUseCount >= coupon.PerCustomerLimit)
                return InvalidCoupon("You have already used this coupon maximum number of times.");

            // NEW CUSTOMER ELIGIBILITY
            if (coupon.Eligibility == "NewCustomersOnly")
            {
                bool hasPreviousAppointment = await HasPreviousAppointmentAsync(salonId,request.CustomerId,request.CustomerEmail,request.CustomerPhone);

                if (hasPreviousAppointment)
                    return InvalidCoupon("This coupon is valid only for new customers.");
            }

            decimal discount;

            if (coupon.DiscountType == "Percentage")
            {
                discount = request.BookingAmount *coupon.DiscountValue / 100m;

                if (coupon.MaximumDiscount.HasValue)
                {
                    discount = Math.Min(discount,coupon.MaximumDiscount.Value);
                }
            }
            else
            {
                discount = coupon.DiscountValue;
            }

            discount = Math.Min(discount, request.BookingAmount);
            discount = Math.Round(discount, 2);

            decimal finalAmount = request.BookingAmount - discount;

            return new ValidateCouponResponseDto
            {
                IsValid = true,
                Message = "Coupon applied successfully.",
                CouponId = coupon.CouponId,
                CouponCode = coupon.Code,
                OriginalAmount = request.BookingAmount,
                DiscountAmount = discount,
                FinalAmount = finalAmount
            };
        }

        // CHECK PREVIOUS APPOINTMENTS
        private async Task<bool> HasPreviousAppointmentAsync(int salonId,int? customerId,string? email,string? phone)
        {
            var query = _context.Appointments
                .AsNoTracking()
                .Where(a => a.SalonId == salonId);

            if (customerId.HasValue)
            {
                return await query.AnyAsync(a => a.CustomerId == customerId.Value);
            }

            if (!string.IsNullOrWhiteSpace(email) || !string.IsNullOrWhiteSpace(phone))
            {
                return await query.AnyAsync(a => (!string.IsNullOrWhiteSpace(email) && a.CustomerEmail != null && a.CustomerEmail.ToLower() == email.Trim().ToLower()) || (!string.IsNullOrWhiteSpace(phone) && a.CustomerPhone == phone.Trim()));
            }

            // Without customer identity, cannot verify new-customer eligibility.
            return true;
        }
        // VALIDATE COUPON DEFINITION
        private static string? ValidateCouponDefinition(string discountType,decimal discountValue,decimal? maximumDiscount,DateTime startDate,DateTime expiryDate,int perCustomerLimit,string eligibility)
        {
            if (discountType != "Percentage" && discountType != "Fixed")
                return "Discount type must be Percentage or Fixed.";

            if (discountValue <= 0)
                return "Discount value must be greater than zero.";

            if (discountType == "Percentage" && discountValue > 100)
                return "Percentage discount cannot exceed 100.";

            if (discountType == "Fixed" && maximumDiscount.HasValue)
                return "Maximum discount is only applicable to percentage coupons.";

            if (maximumDiscount.HasValue && maximumDiscount.Value <= 0)
                return "Maximum discount must be greater than zero.";

            if (startDate >= expiryDate)
                return "Expiry date must be after start date.";

            if (perCustomerLimit < 1)
                return "Per customer limit must be at least 1.";

            if (eligibility != "AllCustomers" && eligibility != "NewCustomersOnly")
                return "Invalid coupon eligibility.";

            return null;
        }

        private static string NormalizeCode(string? code)
        {
            return code?.Trim().ToUpperInvariant() ?? string.Empty;
        }

        private static ValidateCouponResponseDto InvalidCoupon(string message)
        {
            return new ValidateCouponResponseDto
            {
                IsValid = false,
                Message = message
            };
        }

        private static ApiResponse<T> Failure<T>(string message)
        {
            return new ApiResponse<T>
            {
                Success = false,
                Message = message,
                Data = default
            };
        }

        // MAP ENTITY TO RESPONSE DTO
        private static CouponResponseDto MapCoupon(Coupon coupon)
        {
            return new CouponResponseDto
            {
                CouponId = coupon.CouponId,
                Code = coupon.Code,
                Description = coupon.Description,
                DiscountType = coupon.DiscountType,
                DiscountValue = coupon.DiscountValue,
                MinimumBookingAmount = coupon.MinimumBookingAmount,
                MaximumDiscount = coupon.MaximumDiscount,
                StartDate = coupon.StartDate,
                ExpiryDate = coupon.ExpiryDate,
                UsageLimit = coupon.UsageLimit,
                PerCustomerLimit = coupon.PerCustomerLimit,
                Eligibility = coupon.Eligibility,
                IsActive = coupon.IsActive,
                TotalUsed = coupon.CouponUsages?.Count ?? 0,
                CreatedAt = coupon.CreatedAt
            };
        }
    }
}
