

using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.Customers;
using SalonSphere.Application.Helper;

namespace SalonSphere.Application.Interfaces
{

        public interface ICustomerService
        {
            Task<ApiResponse<List<CustomerResDto>>> GetAllAsync(
                string? search,
                string? status,
                string? type);

            Task<ApiResponse<CustomerResDto?>> GetByIdAsync(int id);

            Task<ApiResponse<CustomerResDto>> CreateAsync(
                CreateCustomerReqDto request);

            Task<ApiResponse<CustomerResDto?>> UpdateAsync(
                int id,
                UpdateCustomerReqDto request);

            Task<ApiResponse<bool>> UpdateStatusAsync(int id, bool isActive);

            Task<ApiResponse<bool>> DeleteAsync(int id);
        }
    }

