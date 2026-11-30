

using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.Settings;
using SalonSphere.Application.Helper;

namespace SalonSphere.Application.Interfaces
{
    public interface ISalonService
    {
        Task<ApiResponse<SalonDetailsDto?>> GetMySalonAsync(int userId);
        Task<ApiResponse<SalonDetailsDto?>> UpdateSalonAsync(int userId, UpdateSalonReqDto request);
        Task<ApiResponse<List<BusinessHoursDto>>> GetBusinessHoursAsync(int userId);
        Task<ApiResponse<bool>> UpdateBusinessHoursAsync(int userId,List<BusinessHoursDto> hours);
        Task<ApiResponse<AppointmentPreferenceDto?>> GetAppointmentPreferencesAsync(int userId);
        Task<ApiResponse<AppointmentPreferenceDto>> UpdateAppointmentPreferencesAsync(int userId,UpdateAppointmentPreferenceDto request);
        Task<ApiResponse<NotificationPreferencesResDto?>>GetNotificationPreferencesAsync(int userId);
        Task<ApiResponse<NotificationPreferencesResDto?>>UpdateNotificationPreferencesAsync(int userId,UpdateNotificationPreferencesReqDto request);
    }
}
