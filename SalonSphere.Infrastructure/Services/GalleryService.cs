
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SalonSphere.Application.DTOs.Gallery;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.Security.Claims;

namespace SalonSphere.Infrastructure.Services
{
    public class GalleryService : IGalleryService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWebHostEnvironment _environment;

        private const long MaxImageSize = 10 * 1024 * 1024;
        private const long MaxVideoSize = 100 * 1024 * 1024;
        private const long MaxThumbnailSize = 5 * 1024 * 1024;

        private static readonly string[] AllowedImageExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private static readonly string[] AllowedVideoExtensions =
        {
            ".mp4", ".webm"
        };

        public GalleryService(
            ApplicationDbContext context,
            IHttpContextAccessor httpContextAccessor,
            IWebHostEnvironment environment)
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

        // Upload Gallery Image / Video
        public async Task<ApiResponse<GalleryResponseDto>> UploadAsync(
            GalleryUploadRequestDto request)
        {
            var uploadedFiles = new List<string>();

            try
            {
                var salonId = await GetSalonIdAsync();

                if (request.File == null || request.File.Length == 0)
                {
                    return new ApiResponse<GalleryResponseDto>
                    {
                        Success = false,
                        Message = "Please select an image or video file."
                    };
                }

                var validation = ValidateMediaFile(request.File);

                if (!validation.IsValid)
                {
                    return new ApiResponse<GalleryResponseDto>
                    {
                        Success = false,
                        Message = validation.Message
                    };
                }

                var mediaType = validation.MediaType!;

                if (request.Thumbnail != null)
                {
                    var thumbnailValidation = ValidateThumbnail(request.Thumbnail);

                    if (!thumbnailValidation.IsValid)
                    {
                        return new ApiResponse<GalleryResponseDto>
                        {
                            Success = false,
                            Message = thumbnailValidation.Message
                        };
                    }
                }

                var mediaUrl = await SaveFileAsync(
                    request.File,
                    mediaType == "Image" ? "images" : "videos");

                uploadedFiles.Add(mediaUrl);

                string? thumbnailUrl = null;

                if (request.Thumbnail != null)
                {
                    thumbnailUrl = await SaveFileAsync(
                        request.Thumbnail,
                        "thumbnails");

                    uploadedFiles.Add(thumbnailUrl);
                }

                var galleryMedia = new GalleryMedia
                {
                    SalonId = salonId,
                    Title = request.Title,
                    Description = request.Description,
                    MediaType = mediaType,
                    Category = request.Category,
                    MediaUrl = mediaUrl,
                    ThumbnailUrl = thumbnailUrl,
                    IsActive = request.IsActive,
                    DisplayOrder = request.DisplayOrder,
                    CreatedAt = DateTime.UtcNow
                };

                _context.GalleryMedia.Add(galleryMedia);
                await _context.SaveChangesAsync();

                return new ApiResponse<GalleryResponseDto>
                {
                    Success = true,
                    Message = "Gallery media uploaded successfully.",
                    Data = MapToDto(galleryMedia)
                };
            }
            catch (Exception ex)
            {
                await DeleteFilesAsync(uploadedFiles);

                return new ApiResponse<GalleryResponseDto>
                {
                    Success = false,
                    Message = ex.GetBaseException().Message
                };
            }
        }

        // Get All Gallery Items For Logged-in Salon
        public async Task<ApiResponse<List<GalleryResponseDto>>> GetAllAsync()
        {
            try
            {
                var salonId = await GetSalonIdAsync();

                var galleryItems = await _context.GalleryMedia
                    .AsNoTracking()
                    .Where(x => x.SalonId == salonId)
                    .OrderBy(x => x.DisplayOrder)
                    .ThenByDescending(x => x.CreatedAt)
                    .ToListAsync();

                return new ApiResponse<List<GalleryResponseDto>>
                {
                    Success = true,
                    Message = "Gallery items retrieved successfully.",
                    Data = galleryItems.Select(MapToDto).ToList()
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse<List<GalleryResponseDto>>
                {
                    Success = false,
                    Message = ex.GetBaseException().Message
                };
            }
        }

        // Get Gallery Item By Id
        public async Task<ApiResponse<GalleryResponseDto?>> GetByIdAsync(int id)
        {
            try
            {
                var salonId = await GetSalonIdAsync();

                var galleryMedia = await _context.GalleryMedia
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.GalleryMediaId == id &&
                        x.SalonId == salonId);

                if (galleryMedia == null)
                {
                    return new ApiResponse<GalleryResponseDto?>
                    {
                        Success = false,
                        Message = "Gallery item not found."
                    };
                }

                return new ApiResponse<GalleryResponseDto?>
                {
                    Success = true,
                    Message = "Gallery item retrieved successfully.",
                    Data = MapToDto(galleryMedia)
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse<GalleryResponseDto?>
                {
                    Success = false,
                    Message = ex.GetBaseException().Message
                };
            }
        }

        // Update Gallery Item
        public async Task<ApiResponse<GalleryResponseDto?>> UpdateAsync(
            GalleryUpdateRequestDto request)
        {
            var uploadedFiles = new List<string>();

            try
            {
                var salonId = await GetSalonIdAsync();

                // Get Gallery Item By Id And SalonId
                var galleryMedia = await _context.GalleryMedia
                    .FirstOrDefaultAsync(x =>
                        x.GalleryMediaId == request.GalleryMediaId &&
                        x.SalonId == salonId);

                if (galleryMedia == null)
                {
                    return new ApiResponse<GalleryResponseDto?>
                    {
                        Success = false,
                        Message = "Gallery item not found."
                    };
                }

                var oldMediaUrl = galleryMedia.MediaUrl;
                var oldThumbnailUrl = galleryMedia.ThumbnailUrl;

                if (request.Thumbnail != null)
                {
                    var thumbnailValidation = ValidateThumbnail(request.Thumbnail);

                    if (!thumbnailValidation.IsValid)
                    {
                        return new ApiResponse<GalleryResponseDto?>
                        {
                            Success = false,
                            Message = thumbnailValidation.Message
                        };
                    }
                }

                // Replace Media File If New File Is Provided
                if (request.File != null)
                {
                    if (request.File.Length == 0)
                    {
                        return new ApiResponse<GalleryResponseDto?>
                        {
                            Success = false,
                            Message = "Selected media file is empty."
                        };
                    }

                    var validation = ValidateMediaFile(request.File);

                    if (!validation.IsValid)
                    {
                        return new ApiResponse<GalleryResponseDto?>
                        {
                            Success = false,
                            Message = validation.Message
                        };
                    }

                    var newMediaType = validation.MediaType!;

                    var newMediaUrl = await SaveFileAsync(
                        request.File,
                        newMediaType == "Image" ? "images" : "videos");

                    uploadedFiles.Add(newMediaUrl);

                    galleryMedia.MediaUrl = newMediaUrl;
                    galleryMedia.MediaType = newMediaType;

                    // Clear old thumbnail when media is replaced.
                    galleryMedia.ThumbnailUrl = null;
                }

                // Replace Thumbnail If New Thumbnail Is Provided
                if (request.Thumbnail != null)
                {
                    var newThumbnailUrl = await SaveFileAsync(
                        request.Thumbnail,
                        "thumbnails");

                    uploadedFiles.Add(newThumbnailUrl);
                    galleryMedia.ThumbnailUrl = newThumbnailUrl;
                }

                galleryMedia.Title = request.Title;
                galleryMedia.Description = request.Description;
                galleryMedia.Category = request.Category;
                galleryMedia.IsActive = request.IsActive;
                galleryMedia.DisplayOrder = request.DisplayOrder;

                await _context.SaveChangesAsync();

                // Delete old files only after successful database update.
                if (oldMediaUrl != galleryMedia.MediaUrl)
                    await DeleteFileAsync(oldMediaUrl);

                if (oldThumbnailUrl != galleryMedia.ThumbnailUrl)
                    await DeleteFileAsync(oldThumbnailUrl);

                return new ApiResponse<GalleryResponseDto?>
                {
                    Success = true,
                    Message = "Gallery item updated successfully.",
                    Data = MapToDto(galleryMedia)
                };
            }
            catch (Exception ex)
            {
                await DeleteFilesAsync(uploadedFiles);

                return new ApiResponse<GalleryResponseDto?>
                {
                    Success = false,
                    Message = ex.GetBaseException().Message
                };
            }
        }

        // Activate / Deactivate Gallery Item
        public async Task<ApiResponse<bool>> UpdateStatusAsync(
            int id,
            bool isActive)
        {
            try
            {
                var salonId = await GetSalonIdAsync();

                var galleryMedia = await _context.GalleryMedia
                    .FirstOrDefaultAsync(x =>
                        x.GalleryMediaId == id &&
                        x.SalonId == salonId);

                if (galleryMedia == null)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Gallery item not found.",
                        Data = false
                    };
                }

                galleryMedia.IsActive = isActive;

                await _context.SaveChangesAsync();

                return new ApiResponse<bool>
                {
                    Success = true,
                    Message = isActive
                        ? "Gallery item published successfully."
                        : "Gallery item unpublished successfully.",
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

        // Delete Gallery Item
        public async Task<ApiResponse<bool>> DeleteAsync(int id)
        {
            try
            {
                var salonId = await GetSalonIdAsync();

                var galleryMedia = await _context.GalleryMedia
                    .FirstOrDefaultAsync(x =>
                        x.GalleryMediaId == id &&
                        x.SalonId == salonId);

                if (galleryMedia == null)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Gallery item not found.",
                        Data = false
                    };
                }

                var mediaUrl = galleryMedia.MediaUrl;
                var thumbnailUrl = galleryMedia.ThumbnailUrl;

                _context.GalleryMedia.Remove(galleryMedia);
                await _context.SaveChangesAsync();

                await DeleteFileAsync(mediaUrl);
                await DeleteFileAsync(thumbnailUrl);

                return new ApiResponse<bool>
                {
                    Success = true,
                    Message = "Gallery item deleted successfully.",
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

        // Validate Image / Video
        private static (bool IsValid, string? MediaType, string Message)
            ValidateMediaFile(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            string mediaType;
            long maxSize;
            string expectedContentType;

            if (AllowedImageExtensions.Contains(extension))
            {
                mediaType = "Image";
                maxSize = MaxImageSize;

                expectedContentType = extension switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".webp" => "image/webp",
                    _ => string.Empty
                };
            }
            else if (AllowedVideoExtensions.Contains(extension))
            {
                mediaType = "Video";
                maxSize = MaxVideoSize;

                expectedContentType = extension switch
                {
                    ".mp4" => "video/mp4",
                    ".webm" => "video/webm",
                    _ => string.Empty
                };
            }
            else
            {
                return (false, null,
                    "Only JPG, JPEG, PNG, WEBP, MP4 and WEBM files are allowed.");
            }

            if (file.Length > maxSize)
            {
                return (false, null,
                    mediaType == "Image"
                        ? "Image size must not exceed 10 MB."
                        : "Video size must not exceed 100 MB.");
            }

            if (!string.IsNullOrWhiteSpace(file.ContentType) &&
                !string.Equals(
                    file.ContentType,
                    expectedContentType,
                    StringComparison.OrdinalIgnoreCase))
            {
                return (false, null, "Invalid file content type.");
            }

            return (true, mediaType, string.Empty);
        }

        // Validate Thumbnail
        private static (bool IsValid, string Message)
            ValidateThumbnail(IFormFile thumbnail)
        {
            if (thumbnail.Length == 0)
                return (false, "Thumbnail file is empty.");

            var extension = Path.GetExtension(thumbnail.FileName).ToLowerInvariant();

            if (!AllowedImageExtensions.Contains(extension))
                return (false, "Thumbnail must be JPG, JPEG, PNG or WEBP.");

            if (thumbnail.Length > MaxThumbnailSize)
                return (false, "Thumbnail size must not exceed 5 MB.");

            var expectedContentType = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => string.Empty
            };

            if (!string.IsNullOrWhiteSpace(thumbnail.ContentType) &&
                !string.Equals(
                    thumbnail.ContentType,
                    expectedContentType,
                    StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Invalid thumbnail content type.");
            }

            return (true, string.Empty);
        }

        // Save File To wwwroot/uploads/gallery
        private async Task<string> SaveFileAsync(
            IFormFile file,
            string folder)
        {
            var webRootPath = _environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
                webRootPath = Path.Combine(_environment.ContentRootPath, "wwwroot");

            var folderPath = Path.Combine(
                webRootPath,
                "uploads",
                "gallery",
                folder);

            Directory.CreateDirectory(folderPath);

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{extension}";

            var filePath = Path.Combine(folderPath, fileName);

            await using (var stream = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/gallery/{folder}/{fileName}";
        }

        // Delete Single Physical File
        private async Task DeleteFileAsync(string? fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl))
                return;

            var webRootPath = _environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
                webRootPath = Path.Combine(_environment.ContentRootPath, "wwwroot");

            var relativePath = fileUrl.TrimStart('/')
                .Replace('/', Path.DirectorySeparatorChar);

            var rootPath = Path.GetFullPath(webRootPath);
            var filePath = Path.GetFullPath(Path.Combine(rootPath, relativePath));

            // Ensure that the resolved file is inside wwwroot.
            var rootWithSeparator = rootPath.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

            if (!filePath.StartsWith(
                rootWithSeparator,
                StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (File.Exists(filePath))
                await Task.Run(() => File.Delete(filePath));
        }

        // Delete Multiple Files
        private async Task DeleteFilesAsync(IEnumerable<string> fileUrls)
        {
            foreach (var fileUrl in fileUrls)
            {
                try
                {
                    await DeleteFileAsync(fileUrl);
                }
                catch
                {
                    // Ignore cleanup errors.
                }
            }
        }

        // Entity To DTO Mapping
        private static GalleryResponseDto MapToDto(GalleryMedia galleryMedia)
        {
            return new GalleryResponseDto
            {
                GalleryMediaId = galleryMedia.GalleryMediaId,
                Title = galleryMedia.Title,
                Description = galleryMedia.Description,
                MediaType = galleryMedia.MediaType,
                Category = galleryMedia.Category,
                MediaUrl = galleryMedia.MediaUrl,
                ThumbnailUrl = galleryMedia.ThumbnailUrl,
                IsActive = galleryMedia.IsActive,
                DisplayOrder = galleryMedia.DisplayOrder,
                CreatedAt = galleryMedia.CreatedAt
            };
        }
    }
}
