
namespace SalonSphere.Application.DTOs.Common
{
    public class PublicStaffResDto
    {
        public int StaffId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Designation { get; set; }
        public string? ProfileImage { get; set; }
    }
}
