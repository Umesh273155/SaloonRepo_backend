

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.SalonServices;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.Security.Claims;

namespace SalonSphere.Infrastructure.Services
{
    public class SalonOfferingService : ISalonOfferingService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWebHostEnvironment _environment;

        private const long MaxImageSize = 10 * 1024 * 1024;

        private static readonly string[] AllowedImageExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        public SalonOfferingService(ApplicationDbContext context,IHttpContextAccessor httpContextAccessor,IWebHostEnvironment environment)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _environment = environment;
        }

        // Get Logged-in User's SalonId
        private async Task<int> GetSalonIdAsync()
        {
            var userIdClaim = _httpContextAccessor.HttpContext?
                .User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
                throw new UnauthorizedAccessException("Invalid user authentication.");

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UserId == userId);

            if (user == null)
                throw new InvalidOperationException("User not found.");

            if (!user.SalonId.HasValue)
                throw new InvalidOperationException("No salon is associated with this user.");

            return user.SalonId.Value;
        }

        // Create Service
        public async Task<ApiResponse<ServiceResDto>> CreateServiceAsync(CreateServiceReqDto request)
        {
            var uploadedFiles = new List<string>();

            try
            {
                var salonId = await GetSalonIdAsync();

                var category = await _context.ServiceCategories
                    .FirstOrDefaultAsync(x => x.CategoryId == request.CategoryId && x.IsActive);

                if (category == null)
                {
                    return new ApiResponse<ServiceResDto>
                    {
                        Success = false,
                        Message = "Invalid or inactive service category."
                    };
                }

                string? imageUrl = null;

                // Validate and Upload Image
                if (request.Image != null)
                {
                    var validation = ValidateImage(request.Image);

                    if (!validation.IsValid)
                    {
                        return new ApiResponse<ServiceResDto>
                        {
                            Success = false,
                            Message = validation.Message
                        };
                    }

                    imageUrl = await SaveImageAsync(request.Image);
                    uploadedFiles.Add(imageUrl);
                }

                var service = new Service
                {
                    SalonId = salonId,
                    ServiceName = request.ServiceName,
                    CategoryId = category.CategoryId,
                    Category = category,
                    Description = request.Description,
                    DurationMinutes = request.DurationMinutes,
                    Price = request.Price,
                    ImageUrl = imageUrl,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Services.Add(service);
                await _context.SaveChangesAsync();

                return new ApiResponse<ServiceResDto>
                {
                    Success = true,
                    Message = "Service created successfully.",
                    Data = MapToDto(service)
                };
            }
            catch (Exception ex)
            {
                await DeleteFilesAsync(uploadedFiles);

                return new ApiResponse<ServiceResDto>
                {
                    Success = false,
                    Message = ex.GetBaseException().Message
                };
            }
        }

        // Update Service
        public async Task<ApiResponse<ServiceResDto>> UpdateServiceAsync(int serviceId,UpdateServiceReqDto request)
        {
            var uploadedFiles = new List<string>();

            try
            {
                var salonId = await GetSalonIdAsync();

                var service = await _context.Services
                    .Include(x => x.Category)
                    .FirstOrDefaultAsync(x => x.ServiceId == serviceId && x.SalonId == salonId);

                if (service == null)
                {
                    return new ApiResponse<ServiceResDto>
                    {
                        Success = false,
                        Message = "Service not found."
                    };
                }

                var category = await _context.ServiceCategories
                    .FirstOrDefaultAsync(x => x.CategoryId == request.CategoryId && x.IsActive);

                if (category == null)
                {
                    return new ApiResponse<ServiceResDto>
                    {
                        Success = false,
                        Message = "Invalid or inactive service category."
                    };
                }

                var oldImageUrl = service.ImageUrl;

                // Replace Image Only When New Image Is Provided
                if (request.Image != null)
                {
                    var validation = ValidateImage(request.Image);

                    if (!validation.IsValid)
                    {
                        return new ApiResponse<ServiceResDto>
                        {
                            Success = false,
                            Message = validation.Message
                        };
                    }

                    var newImageUrl = await SaveImageAsync(request.Image);
                    uploadedFiles.Add(newImageUrl);

                    service.ImageUrl = newImageUrl;
                }

                service.ServiceName = request.ServiceName;
                service.CategoryId = category.CategoryId;
                service.Category = category;
                service.Description = request.Description;
                service.DurationMinutes = request.DurationMinutes;
                service.Price = request.Price;
                service.IsActive = request.IsActive;

                await _context.SaveChangesAsync();

                // Delete Old Image After Successful Database Update
                if (oldImageUrl != service.ImageUrl)
                {
                    try
                    {
                        await DeleteImageAsync(oldImageUrl);
                    }
                    catch
                    {
       
                    }
                }

                return new ApiResponse<ServiceResDto>
                {
                    Success = true,
                    Message = "Service updated successfully.",
                    Data = MapToDto(service)
                };
            }
            catch (Exception ex)
            {
                await DeleteFilesAsync(uploadedFiles);

                return new ApiResponse<ServiceResDto>
                {
                    Success = false,
                    Message = ex.GetBaseException().Message
                };
            }
        }

        // Get All Services
        public async Task<ApiResponse<IEnumerable<ServiceResDto>>>GetAllServicesAsync()
        {
            try
            {
                var salonId = await GetSalonIdAsync();

                var services = await _context.Services
                    .AsNoTracking()
                    .Include(x => x.Category)
                    .Where(x => x.SalonId == salonId)
                    .OrderByDescending(x => x.CreatedAt)
                    .ToListAsync();

                return new ApiResponse<IEnumerable<ServiceResDto>>
                {
                    Success = true,
                    Message = "Services retrieved successfully.",
                    Data = services.Select(MapToDto).ToList()
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse<IEnumerable<ServiceResDto>>
                {
                    Success = false,
                    Message = ex.GetBaseException().Message
                };
            }
        }

        // Get Service By Id
        public async Task<ApiResponse<ServiceResDto?>>GetServiceByIdAsync(int serviceId)
        {
            try
            {
                var salonId = await GetSalonIdAsync();

                var service = await _context.Services
                    .AsNoTracking()
                    .Include(x => x.Category)
                    .FirstOrDefaultAsync(x => x.ServiceId == serviceId && x.SalonId == salonId);

                if (service == null)
                {
                    return new ApiResponse<ServiceResDto?>
                    {
                        Success = false,
                        Message = "Service not found."
                    };
                }

                return new ApiResponse<ServiceResDto?>
                {
                    Success = true,
                    Message = "Service retrieved successfully.",
                    Data = MapToDto(service)
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse<ServiceResDto?>
                {
                    Success = false,
                    Message = ex.GetBaseException().Message
                };
            }
        }

        // Activate / Deactivate Service
        public async Task<ApiResponse<bool>>ActivateDeactivateServiceAsync(int serviceId, bool isActive)
        {
            try
            {
                var salonId = await GetSalonIdAsync();

                var service = await _context.Services
                    .FirstOrDefaultAsync(x => x.ServiceId == serviceId && x.SalonId == salonId);

                if (service == null)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Service not found.",
                        Data = false
                    };
                }

                service.IsActive = isActive;

                await _context.SaveChangesAsync();

                return new ApiResponse<bool>
                {
                    Success = true,
                    Message = isActive
                        ? "Service activated successfully."
                        : "Service deactivated successfully.",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = ex.GetBaseException().Message,
                    Data = false
                };
            }
        }

        // Validate Service Image
        private static (bool IsValid, string Message) ValidateImage(IFormFile image)
        {
            if (image.Length == 0)
                return (false, "Selected image file is empty.");

            var extension = Path.GetExtension(image.FileName)
                .ToLowerInvariant();

            if (!AllowedImageExtensions.Contains(extension))
            {
                return (false,
                    "Only JPG, JPEG, PNG and WEBP images are allowed.");
            }

            if (image.Length > MaxImageSize)
            {
                return (false,
                    "Image size must not exceed 10 MB.");
            }

            var expectedContentType = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => string.Empty
            };

            if (!string.Equals(
                image.ContentType,
                expectedContentType,
                StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Invalid image content type.");
            }

            return (true, string.Empty);
        }

        // Save Image To wwwroot/uploads/services
        private async Task<string> SaveImageAsync(IFormFile image)
        {
            var webRootPath = _environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                webRootPath = Path.Combine(_environment.ContentRootPath,"wwwroot");
            }

            var folderPath = Path.Combine(webRootPath,"uploads","services");

            Directory.CreateDirectory(folderPath);

            var extension = Path.GetExtension(image.FileName)
                .ToLowerInvariant();

            var fileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(folderPath, fileName);

            await using (var stream = new FileStream(filePath,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                await image.CopyToAsync(stream);
            }

            return $"/uploads/services/{fileName}";
        }

        // Delete Physical Image
        private async Task DeleteImageAsync(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                return;

            var webRootPath = _environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                webRootPath = Path.Combine(_environment.ContentRootPath,"wwwroot");
            }

            var relativePath = imageUrl.TrimStart('/')
                .Replace('/', Path.DirectorySeparatorChar);

            var rootPath = Path.GetFullPath(webRootPath);
            var filePath = Path.GetFullPath(
                Path.Combine(rootPath, relativePath));

            var rootWithSeparator = rootPath.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            if (!filePath.StartsWith(
                rootWithSeparator,
                StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (File.Exists(filePath))
            {
                await Task.Run(() => File.Delete(filePath));
            }
        }

        // Delete Newly Uploaded Files If Operation Fails
        private async Task DeleteFilesAsync(IEnumerable<string> fileUrls)
        {
            foreach (var fileUrl in fileUrls)
            {
                try
                {
                    await DeleteImageAsync(fileUrl);
                }
                catch
                {
                    // Ignore cleanup errors.
                }
            }
        }

        // Entity To DTO Mapping
        private static ServiceResDto MapToDto(Service service)
        {
            return new ServiceResDto
            {
                ServiceId = service.ServiceId,
                ServiceName = service.ServiceName,
                CategoryId = service.CategoryId,
                CategoryName = service.Category?.CategoryName
                    ?? string.Empty,
                Description = service.Description,
                DurationMinutes = service.DurationMinutes,
                Price = service.Price,
                ImageUrl = service.ImageUrl,
                IsActive = service.IsActive
            };
        }
    }
}
