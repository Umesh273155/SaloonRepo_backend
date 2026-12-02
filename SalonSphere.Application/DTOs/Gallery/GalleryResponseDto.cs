
namespace SalonSphere.Application.DTOs.Gallery
{
    public class GalleryResponseDto
    {
        public int GalleryMediaId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string MediaType { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string MediaUrl { get; set; } = string.Empty;

        public string? ThumbnailUrl { get; set; }

        public bool IsActive { get; set; }

        public int DisplayOrder { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
