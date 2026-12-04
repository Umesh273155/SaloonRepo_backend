

using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.Common;
using SalonSphere.Application.DTOs.Gallery;
using SalonSphere.Application.Helper;

namespace SalonSphere.Application.Interfaces
{
    public interface ICommonService
    {
        Task<ApiResponse<List<ServiceCategoryResDto>>> GetServiceCategoriesAsync();
        Task<ApiResponse<IEnumerable<DesignationResDto>>> GetDesignationsAsync();
        Task<ApiResponse<List<GalleryResponseDto>>> GetPublicGalleryAsync();
        Task<ApiResponse<List<ServiceResDto>>> GetPublicServicesAsync();
        Task<ApiResponse<List<PublicStaffResDto>>> GetPublicStaffAsync();
    }
}
