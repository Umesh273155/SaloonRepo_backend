

using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.Appointments;
using SalonSphere.Application.Helper;

namespace SalonSphere.Application.Interfaces
{
    public interface IAppointmentService
    {
        Task<ApiResponse<List<AppointmentResDto>>> GetAllAsync(string? search,string? status,DateTime? date,int? staffId);

        Task<ApiResponse<AppointmentResDto?>> GetByIdAsync(int id);

        Task<ApiResponse<AppointmentResDto>> CreateAsync(CreateAppointmentReqDto request);

        Task<ApiResponse<AppointmentResDto?>> UpdateAsync(int id,UpdateAppointmentReqDto request);

        Task<ApiResponse<bool>> UpdateStatusAsync(int id,string status);

        Task<ApiResponse<bool>> CancelAsync(int id);

        Task<ApiResponse<AppointmentResDto>> CreatePublicAsync(CreatePublicAppointmentReqDto request);
    }
}
