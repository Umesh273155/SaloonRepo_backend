
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SalonSphere.Application.DTOs.Gallery
{
    public class GalleryUpdateRequestDto
    {
        public int GalleryMediaId { get; set; }
        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [StringLength(100)]
        public string Category { get; set; } = string.Empty;

        public IFormFile? File { get; set; }

        public IFormFile? Thumbnail { get; set; }

        public bool IsActive { get; set; }

        public int DisplayOrder { get; set; }
    }
}
