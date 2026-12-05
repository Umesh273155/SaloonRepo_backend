using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.Common;
using SalonSphere.Application.DTOs.Gallery;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Infrastructure.Data;

namespace SalonSphere.Infrastructure.Services
{
    public class CommonService : ICommonService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public CommonService(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<ApiResponse<List<ServiceResDto>>> GetPublicServicesAsync()
        {
            try
            {
                int salonId = _configuration.GetValue<int>("SalonSettings:SalonId");

                if (salonId <= 0)
                {
                    return new ApiResponse<List<ServiceResDto>>
                    {
                        Success = false,
                        Message = "Salon configuration is missing.",
                        Data = new List<ServiceResDto>()
                    };
                }

                var services = await _context.Services
                    .AsNoTracking()
                    .Include(x => x.Category)
                    .Where(x => x.SalonId == salonId && x.IsActive)
                    .OrderBy(x => x.ServiceName)
                    .Select(x => new ServiceResDto
                    {
                        ServiceId = x.ServiceId,
                        ServiceName = x.ServiceName,
                        CategoryId = x.CategoryId,
                        CategoryName = x.Category.CategoryName,
                        Description = x.Description,
                        DurationMinutes = x.DurationMinutes,
                        Price = x.Price,
                        ImageUrl = x.ImageUrl
                    })
                    .ToListAsync();

                return new ApiResponse<List<ServiceResDto>>
                {
                    Success = true,
                    Message = "Services fetched successfully.",
                    Data = services
                };
            }
            catch (Exception)
            {
                return new ApiResponse<List<ServiceResDto>>
                {
                    Success = false,
                    Message = "Unable to fetch services.",
                    Data = new List<ServiceResDto>()
                };
            }
        }


        public async Task<ApiResponse<List<ServiceCategoryResDto>>> GetServiceCategoriesAsync()
        {
            var categories = await _context.ServiceCategories.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.CategoryName)
                .Select(x => new ServiceCategoryResDto
                {
                    CategoryId = x.CategoryId,
                    CategoryName = x.CategoryName,
                    Description = x.Description,
                    IsActive = x.IsActive
                })
                .ToListAsync();

            return new ApiResponse<List<ServiceCategoryResDto>>
            {
                Success = true,
                Message = "Service categories fetched successfully.",
                Data = categories
            };
        }

        // GET DESIGNATIONS
        public async Task<ApiResponse<IEnumerable<DesignationResDto>>> GetDesignationsAsync()
        {
            var designations = await _context.Designations
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.DesignationId)
                .Select(x => new DesignationResDto
                {
                    DesignationId = x.DesignationId,
                    DesignationName = x.DesignationName
                })
                .ToListAsync();

            return new ApiResponse<IEnumerable<DesignationResDto>>
            {
                Success = true,
                Message = "Designations retrieved successfully.",
                Data = designations
            };
        }

        // GET PUBLIC GALLERY
        public async Task<ApiResponse<List<GalleryResponseDto>>> GetPublicGalleryAsync()
        {
            var salonId = _configuration.GetValue<int>("SalonSettings:SalonId");

            if (salonId <= 0)
            {
                return new ApiResponse<List<GalleryResponseDto>>
                {
                    Success = false,
                    Message = "Invalid SalonId configuration.",
                    Data = new List<GalleryResponseDto>()
                };
            }

            var gallery = await _context.GalleryMedia
                .AsNoTracking()
                .Where(x => x.SalonId == salonId && x.IsActive)
                .OrderBy(x => x.DisplayOrder)
                .ThenByDescending(x => x.CreatedAt)
                .Select(x => new GalleryResponseDto
                {
                    GalleryMediaId = x.GalleryMediaId,
                    Title = x.Title,
                    Description = x.Description,
                    MediaType = x.MediaType,
                    Category = x.Category,
                    MediaUrl = x.MediaUrl,
                    ThumbnailUrl = x.ThumbnailUrl,
                    IsActive = x.IsActive,
                    DisplayOrder = x.DisplayOrder,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync();

            return new ApiResponse<List<GalleryResponseDto>>
            {
                Success = true,
                Message = "Public gallery fetched successfully.",
                Data = gallery
            };
        }


        public async Task<ApiResponse<List<PublicStaffResDto>>> GetPublicStaffAsync()
        {
            try
            {
                int salonId = _configuration.GetValue<int>("SalonSettings:SalonId");

                if (salonId <= 0)
                {
                    return new ApiResponse<List<PublicStaffResDto>>
                    {
                        Success = false,
                        Message = "Salon configuration is missing.",
                        Data = new List<PublicStaffResDto>()
                    };
                }

                var staff = await _context.StaffMembers
                    .AsNoTracking()
                    .Include(x => x.Designation)
                    .Where(x => x.SalonId == salonId && x.IsActive)
                    .OrderBy(x => x.FullName)
                    .Select(x => new PublicStaffResDto
                    {
                        StaffId = x.StaffId,
                        FullName = x.FullName,
                        Designation = x.Designation.DesignationName,
                        ProfileImage = x.ProfileImage
                    })
                    .ToListAsync();

                return new ApiResponse<List<PublicStaffResDto>>
                {
                    Success = true,
                    Message = "Staff fetched successfully.",
                    Data = staff
                };
            }
            catch (Exception)
            {
                return new ApiResponse<List<PublicStaffResDto>>
                {
                    Success = false,
                    Message = "Unable to fetch staff.",
                    Data = new List<PublicStaffResDto>()
                };
            }
        }

    }
}