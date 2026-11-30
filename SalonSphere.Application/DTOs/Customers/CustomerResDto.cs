

namespace SalonSphere.Application.DTOs
{
    public class CustomerResDto
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string Phone { get; set; } = string.Empty;
        public string CustomerType { get; set; } = "New";
        public bool IsActive { get; set; }
        public int TotalVisits { get; set; }
        public decimal TotalSpent { get; set; }
        public DateTime? LastVisit { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
