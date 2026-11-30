
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.Customers;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.Security.Claims;

namespace SalonSphere.Infrastructure.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CustomerService(
            ApplicationDbContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // GET LOGGED-IN USER SALON ID
        private async Task<int> GetSalonIdAsync()
        {
            var userId = _httpContextAccessor.HttpContext?
                .User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userId, out int id))
                throw new UnauthorizedAccessException("Invalid user.");

            var salonId = await _context.Users
                .Where(u => u.UserId == id)
                .Select(u => u.SalonId)
                .FirstOrDefaultAsync();

            if (!salonId.HasValue)
                throw new UnauthorizedAccessException(
                    "Salon not found for logged-in user.");

            return salonId.Value;
        }

        // GET ALL CUSTOMERS
        public async Task<ApiResponse<List<CustomerResDto>>> GetAllAsync(
            string? search,
            string? status,
            string? type)
        {
            int salonId = await GetSalonIdAsync();

            var query = _context.Customers
                .AsNoTracking()
                .Include(c => c.Appointments)
                .Where(c => c.SalonId == salonId);

            // SEARCH
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(c =>
                    c.CustomerName.Contains(search) ||
                    (c.Email != null && c.Email.Contains(search)) ||
                    c.Phone.Contains(search));
            }

            // STATUS FILTER
            if (status == "Active")
                query = query.Where(c => c.IsActive);

            else if (status == "Inactive")
                query = query.Where(c => !c.IsActive);

            // TYPE FILTER
            if (!string.IsNullOrWhiteSpace(type) && type != "All")
                query = query.Where(c => c.CustomerType == type);

            var customers = await query
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            var result = customers.Select(MapCustomer).ToList();

            return new ApiResponse<List<CustomerResDto>>
            {
                Success = true,
                Message = result.Count > 0
                    ? "Customers retrieved successfully."
                    : "No customers found.",
                Data = result
            };
        }

        // GET CUSTOMER BY ID
        public async Task<ApiResponse<CustomerResDto?>> GetByIdAsync(int id)
        {
            int salonId = await GetSalonIdAsync();

            var customer = await _context.Customers
                .AsNoTracking()
                .Include(c => c.Appointments)
                .FirstOrDefaultAsync(c =>
                    c.CustomerId == id &&
                    c.SalonId == salonId);

            if (customer == null)
            {
                return new ApiResponse<CustomerResDto?>
                {
                    Success = false,
                    Message = "Customer not found.",
                    Data = null
                };
            }

            return new ApiResponse<CustomerResDto?>
            {
                Success = true,
                Message = "Customer retrieved successfully.",
                Data = MapCustomer(customer)
            };
        }

        // CREATE CUSTOMER
        public async Task<ApiResponse<CustomerResDto>> CreateAsync(CreateCustomerReqDto request)
        {
            int salonId = await GetSalonIdAsync();

            string phone = request.Phone.Trim();

            bool phoneExists = await _context.Customers.AnyAsync(c =>
                c.SalonId == salonId &&
                c.Phone == phone);

            if (phoneExists)
            {
                return new ApiResponse<CustomerResDto>
                {
                    Success = false,
                    Message = "Customer with this phone number already exists.",
                    Data = null
                };
            }

            string? email = string.IsNullOrWhiteSpace(request.Email)
                ? null
                : request.Email.Trim();

            if (email != null)
            {
                bool emailExists = await _context.Customers.AnyAsync(c =>
                    c.SalonId == salonId &&
                    c.Email == email);

                if (emailExists)
                {
                    return new ApiResponse<CustomerResDto>
                    {
                        Success = false,
                        Message = "Customer with this email already exists.",
                        Data = null
                    };
                }
            }

            var customer = new Customer
            {
                SalonId = salonId,
                CustomerName = request.CustomerName.Trim(),
                Email = email,
                Phone = phone,
                CustomerType = request.CustomerType,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Customers.Add(customer);

            await _context.SaveChangesAsync();

            return new ApiResponse<CustomerResDto>
            {
                Success = true,
                Message = "Customer created successfully.",
                Data = MapCustomer(customer)
            };
        }

        // UPDATE CUSTOMER
        public async Task<ApiResponse<CustomerResDto?>> UpdateAsync(
            int id,
            UpdateCustomerReqDto request)
        {
            int salonId = await GetSalonIdAsync();

            var customer = await _context.Customers
                .Include(c => c.Appointments)
                .FirstOrDefaultAsync(c =>
                    c.CustomerId == id &&
                    c.SalonId == salonId);

            if (customer == null)
            {
                return new ApiResponse<CustomerResDto?>
                {
                    Success = false,
                    Message = "Customer not found.",
                    Data = null
                };
            }

            string phone = request.Phone.Trim();

            bool phoneExists = await _context.Customers.AnyAsync(c =>
                c.SalonId == salonId &&
                c.CustomerId != id &&
                c.Phone == phone);

            if (phoneExists)
            {
                return new ApiResponse<CustomerResDto?>
                {
                    Success = false,
                    Message = "Another customer already uses this phone number.",
                    Data = null
                };
            }

            string? email = string.IsNullOrWhiteSpace(request.Email)
                ? null
                : request.Email.Trim();

            if (email != null)
            {
                bool emailExists = await _context.Customers.AnyAsync(c =>
                    c.SalonId == salonId &&
                    c.CustomerId != id &&
                    c.Email == email);

                if (emailExists)
                {
                    return new ApiResponse<CustomerResDto?>
                    {
                        Success = false,
                        Message = "Another customer already uses this email.",
                        Data = null
                    };
                }
            }

            customer.CustomerName = request.CustomerName.Trim();
            customer.Email = email;
            customer.Phone = phone;
            customer.CustomerType = request.CustomerType;
            customer.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<CustomerResDto?>
            {
                Success = true,
                Message = "Customer updated successfully.",
                Data = MapCustomer(customer)
            };
        }

        // UPDATE CUSTOMER STATUS
        public async Task<ApiResponse<bool>> UpdateStatusAsync(
            int id,
            bool isActive)
        {
            int salonId = await GetSalonIdAsync();

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c =>
                    c.CustomerId == id &&
                    c.SalonId == salonId);

            if (customer == null)
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Customer not found.",
                    Data = false
                };
            }

            customer.IsActive = isActive;
            customer.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<bool>
            {
                Success = true,
                Message = "Customer status updated successfully.",
                Data = true
            };
        }

        // DELETE CUSTOMER (SOFT DELETE)
        public async Task<ApiResponse<bool>> DeleteAsync(int id)
        {
            int salonId = await GetSalonIdAsync();

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c =>
                    c.CustomerId == id &&
                    c.SalonId == salonId);

            if (customer == null)
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Customer not found.",
                    Data = false
                };
            }

            customer.IsActive = false;
            customer.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<bool>
            {
                Success = true,
                Message = "Customer deleted successfully.",
                Data = true
            };
        }

        // MAP ENTITY TO RESPONSE DTO
        private static CustomerResDto MapCustomer(Customer customer)
        {
            var completedAppointments = customer.Appointments?
                .Where(a => a.Status == "Completed")
                .ToList() ?? new List<Appointment>();

            return new CustomerResDto
            {
                CustomerId = customer.CustomerId,
                CustomerName = customer.CustomerName,
                Email = customer.Email,
                Phone = customer.Phone,
                CustomerType = customer.CustomerType,
                IsActive = customer.IsActive,

                TotalVisits = completedAppointments.Count,

                TotalSpent = completedAppointments.Sum(a => a.Amount),

                LastVisit = completedAppointments
                    .Select(a => (DateTime?)a.AppointmentDate)
                    .Max(),

                CreatedAt = customer.CreatedAt
            };
        }
    }
}
