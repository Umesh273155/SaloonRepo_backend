
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace SalonSphere.Application.DTOs.Gallery
{
    public class GalleryUploadRequestDto
    {
        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [StringLength(100)]
        public string Category { get; set; } = string.Empty;

        [Required]
        public IFormFile File { get; set; } = null!;

        public IFormFile? Thumbnail { get; set; }

        public bool IsActive { get; set; } = true;

        public int DisplayOrder { get; set; } = 0;
    }
}
