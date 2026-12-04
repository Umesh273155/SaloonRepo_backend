
using SalonSphere.Application.DTOs.Contacts;
using SalonSphere.Application.Helper;

namespace SalonSphere.Application.Interfaces
{
    public interface IContactService
    {
        Task<ApiResponse<bool>> SubmitInquiryAsync(CreateContactInquiryDto request);
    }
}