
using SalonSphere.Application.DTOs.Coupons;
using SalonSphere.Application.Helper;
using SalonSphere.Core.Entities;

namespace SalonSphere.Application.Interfaces
{
    public interface ICouponService
    {
        Task<ApiResponse<List<CouponResponseDto>>> GetAllAsync();

        Task<ApiResponse<CouponResponseDto?>> GetByIdAsync(int id);

        Task<ApiResponse<CouponResponseDto>> CreateAsync(CreateCouponRequestDto request);

        Task<ApiResponse<CouponResponseDto?>> UpdateAsync(int id, UpdateCouponRequestDto request);

        Task<ApiResponse<bool>> UpdateStatusAsync(int id, bool isActive);

        Task<ApiResponse<List<CouponResponseDto>>> GetActiveCouponsAsync();

        Task<ApiResponse<ValidateCouponResponseDto>> ValidateCouponAsync(ValidateCouponRequestDto request);
        Task<ApiResponse<bool>> ApplyCouponToAppointmentAsync(int salonId, string couponCode, Appointment appointment);

    }
}
