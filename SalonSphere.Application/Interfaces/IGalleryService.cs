using SalonSphere.Application.DTOs.Gallery;
using SalonSphere.Application.Helper;

namespace SalonSphere.Application.Interfaces
{
    public interface IGalleryService
    {
        Task<ApiResponse<GalleryResponseDto>> UploadAsync(GalleryUploadRequestDto request);

        Task<ApiResponse<List<GalleryResponseDto>>> GetAllAsync();

        Task<ApiResponse<GalleryResponseDto?>> GetByIdAsync(int id);

        Task<ApiResponse<GalleryResponseDto?>> UpdateAsync(GalleryUpdateRequestDto request);

        Task<ApiResponse<bool>> UpdateStatusAsync(int id, bool isActive);

        Task<ApiResponse<bool>> DeleteAsync(int id);
    }
}