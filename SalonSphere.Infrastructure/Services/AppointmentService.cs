using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.Appointments;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.Security.Claims;

namespace SalonSphere.Infrastructure.Services
{
    public class AppointmentService : IAppointmentService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;
        private readonly ICouponService _couponService;
        private static readonly string[] ValidStatuses =
       {
            "Pending",
            "Confirmed",
            "Completed",
            "Cancelled"
        };


        // Temporary unique value used until the database generates AppointmentId.
        private static string GenerateTemporaryBookingId()
        {
            return $"TMP{Guid.NewGuid():N}"[..23];
        }

        // Final format: BOK + appointment date (ddMMyyyy) + database identity.
        private static string GenerateBookingId(Appointment appointment)
        {
            return $"BOK{appointment.AppointmentDate:ddMMyyyy}{appointment.AppointmentId}";
        }

        public AppointmentService(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor, IConfiguration configuration, IEmailService emailService, ICouponService couponService)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _emailService = emailService;
            _couponService = couponService;
        }

        // GET LOGGED-IN USER SALON ID
        private async Task<int> GetSalonIdAsync()
        {
            var userId = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userId, out int id))
                throw new UnauthorizedAccessException("Invalid user.");

            var salonId = await _context.Users
                .Where(u => u.UserId == id)
                .Select(u => u.SalonId)
                .FirstOrDefaultAsync();

            if (!salonId.HasValue)
                throw new UnauthorizedAccessException("Salon not found for logged-in user.");

            return salonId.Value;
        }


        // CREATE PUBLIC CUSTOMER APPOINTMENT

        // CREATE PUBLIC CUSTOMER APPOINTMENT
        public async Task<ApiResponse<AppointmentResDto>> CreatePublicAsync(CreatePublicAppointmentReqDto request)
        {
            // 1. GET SALON ID FROM APPSETTINGS
            int salonId = _configuration.GetValue<int>("SalonSettings:SalonId");

            if (salonId <= 0)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Salon configuration is missing or invalid.",
                    Data = null
                };
            }

            // 2. VALIDATE CUSTOMER DETAILS
            if (string.IsNullOrWhiteSpace(request.CustomerName) || string.IsNullOrWhiteSpace(request.CustomerPhone))
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Customer name and phone number are required.",
                    Data = null
                };
            }

            string customerName = request.CustomerName.Trim();
            string customerPhone = request.CustomerPhone.Trim();

            string? customerEmail = string.IsNullOrWhiteSpace(request.CustomerEmail)
                ? null
                : request.CustomerEmail.Trim();

            if (customerName.Length > 150 || customerPhone.Length > 15)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Invalid customer name or phone number.",
                    Data = null
                };
            }

            if (!IsValidEmail(customerEmail))
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Invalid customer email address.",
                    Data = null
                };
            }

            if (request.StaffId.HasValue && request.StaffId.Value <= 0)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Invalid staff selection.",
                    Data = null
                };
            }

            // 3. VALIDATE SERVICE
            var service = await _context.Services
                .FirstOrDefaultAsync(s =>
                    s.ServiceId == request.ServiceId &&
                    s.SalonId == salonId &&
                    s.IsActive);

            if (service == null)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Selected service not found or inactive.",
                    Data = null
                };
            }

            if (service.Price < 0 || service.DurationMinutes <= 0)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Invalid service price or duration.",
                    Data = null
                };
            }

            // 4. VALIDATE APPOINTMENT DATE AND TIME
            if (!IsValidDateTime(request.AppointmentDate, request.AppointmentTime))
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Invalid appointment date or time.",
                    Data = null
                };
            }

            // 5. FIND AVAILABLE STAFF
            Staff? staff = null;

            if (request.StaffId.HasValue)
            {
                // CUSTOMER SELECTED A SPECIFIC STAFF MEMBER
                staff = await _context.StaffMembers
                    .FirstOrDefaultAsync(s =>
                        s.StaffId == request.StaffId.Value &&
                        s.SalonId == salonId &&
                        s.IsActive);

                if (staff == null)
                {
                    return new ApiResponse<AppointmentResDto>
                    {
                        Success = false,
                        Message = "Selected staff member not found or inactive.",
                        Data = null
                    };
                }

                bool isAvailable = await IsStaffAvailableAsync(
                    salonId,
                    staff.StaffId,
                    request.AppointmentDate,
                    request.AppointmentTime,
                    service.DurationMinutes);

                if (!isAvailable)
                {
                    return new ApiResponse<AppointmentResDto>
                    {
                        Success = false,
                        Message = "Selected staff member is not available at this time.",
                        Data = null
                    };
                }
            }
            else
            {
                // ANY AVAILABLE STYLIST
                var availableStaff = await _context.StaffMembers
                    .Where(s => s.SalonId == salonId && s.IsActive)
                    .OrderBy(s => s.StaffId)
                    .ToListAsync();

                foreach (var availableMember in availableStaff)
                {
                    bool isAvailable = await IsStaffAvailableAsync(
                        salonId,
                        availableMember.StaffId,
                        request.AppointmentDate,
                        request.AppointmentTime,
                        service.DurationMinutes);

                    if (isAvailable)
                    {
                        staff = availableMember;
                        break;
                    }
                }

                if (staff == null)
                {
                    return new ApiResponse<AppointmentResDto>
                    {
                        Success = false,
                        Message = "No staff member is available at the selected time.",
                        Data = null
                    };
                }
            }

            // 6. FIND EXISTING CUSTOMER
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c =>
                    c.SalonId == salonId &&
                    c.Phone == customerPhone);

            if (customer != null && !customer.IsActive)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Customer account is inactive. Please contact the salon.",
                    Data = null
                };
            }

            bool isNewCustomer = customer == null;

            if (isNewCustomer)
            {
                customer = new Customer
                {
                    SalonId = salonId,
                    CustomerName = customerName,
                    Phone = customerPhone,
                    Email = customerEmail,
                    CustomerType = "New",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
            }
            else
            {
                // Update email if customer provided one
                if (!string.IsNullOrWhiteSpace(customerEmail))
                {
                    customer!.Email = customerEmail;
                }
            }

            // 7. CREATE APPOINTMENT USING TRANSACTION
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                if (isNewCustomer)
                {
                    _context.Customers.Add(customer!);
                    await _context.SaveChangesAsync();
                }

                var appointment = new Appointment
                {
                    BookingId = GenerateTemporaryBookingId(),
                    SalonId = salonId,

                    CustomerId = customer!.CustomerId,
                    CustomerName = customer.CustomerName,
                    CustomerPhone = customer.Phone,
                    CustomerEmail = customerEmail ?? customer.Email,

                    ServiceId = service.ServiceId,
                    StaffId = staff!.StaffId,

                    AppointmentDate = request.AppointmentDate.Date,
                    AppointmentTime = request.AppointmentTime,

                    // Original service price
                    OriginalAmount = service.Price,
                    DiscountAmount = 0,
                    FinalAmount = service.Price,
                    Amount = service.Price,

                    Status = "Pending",
                    Notes = request.Notes?.Trim(),

                    CreatedAt = DateTime.UtcNow
                };

                // Add appointment to context before applying coupon.
                // CouponUsage and Appointment will be saved together.
                _context.Appointments.Add(appointment);

                // APPLY COUPON IF PROVIDED
                if (!string.IsNullOrWhiteSpace(request.CouponCode))
                {
                    var couponResult = await _couponService.ApplyCouponToAppointmentAsync(salonId, request.CouponCode.Trim(), appointment);

                    if (!couponResult.Success)
                    {
                        await transaction.RollbackAsync();

                        return new ApiResponse<AppointmentResDto>
                        {
                            Success = false,
                            Message = couponResult.Message,
                            Data = null
                        };
                    }
                }

                // First save obtains the database-generated AppointmentId.
                await _context.SaveChangesAsync();

                // Generate and save the final BookingId before transaction commit.
                appointment.BookingId = GenerateBookingId(appointment);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // Set navigation properties for response mapping
                appointment.Service = service;
                appointment.Staff = staff;

                // SEND BOOKING EMAILS TO OWNER AND CUSTOMER
                new Thread(async () =>
                {
                    try
                    {
                        await SendAppointmentBookingEmailsAsync(appointment, request.CouponCode);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Booking email error: {ex.Message}");
                    }
                }).Start();

                return new ApiResponse<AppointmentResDto>
                {
                    Success = true,
                    Message = "Your appointment has been booked successfully.",
                    Data = (await MapAppointmentsWithDetailsAsync(new List<Appointment> { appointment })).First()
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


        // GET ALL APPOINTMENTS
        public async Task<ApiResponse<List<AppointmentResDto>>> GetAllAsync(string? search, string? status, DateTime? date, int? staffId)
        {
            int salonId = await GetSalonIdAsync();

            var query = _context.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.Staff)
                .Where(a => a.SalonId == salonId);

            // SEARCH
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(a => a.CustomerName.Contains(search) || a.CustomerPhone.Contains(search) || a.Service.ServiceName.Contains(search) || a.Staff.FullName.Contains(search));
            }

            // STATUS FILTER
            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                if (!IsValidStatus(status))
                {
                    return new ApiResponse<List<AppointmentResDto>>
                    {
                        Success = false,
                        Message = "Invalid appointment status.",
                        Data = new List<AppointmentResDto>()
                    };
                }

                string normalizedStatus = ValidStatuses.First(s => s.Equals(status, StringComparison.OrdinalIgnoreCase));

                query = query.Where(a => a.Status == normalizedStatus);
            }

            // DATE FILTER
            if (date.HasValue)
            {
                var selectedDate = date.Value.Date;

                query = query.Where(a => a.AppointmentDate >= selectedDate && a.AppointmentDate < selectedDate.AddDays(1));
            }

            // STAFF FILTER
            if (staffId.HasValue)
            {
                query = query.Where(a => a.StaffId == staffId.Value);
            }

            var appointments = await query
                 .OrderBy(a => a.AppointmentDate)
                 .ThenBy(a => a.AppointmentTime)
                 .ToListAsync();

            var result = await MapAppointmentsWithDetailsAsync(appointments);

            return new ApiResponse<List<AppointmentResDto>>
            {
                Success = true,
                Message = result.Count > 0 ? "Appointments retrieved successfully." : "No appointments found.",
                Data = result
            };
        }

        // GET APPOINTMENT BY ID
        public async Task<ApiResponse<AppointmentResDto?>> GetByIdAsync(int id)
        {
            int salonId = await GetSalonIdAsync();

            var appointment = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.Staff)
                .FirstOrDefaultAsync(a => a.AppointmentId == id && a.SalonId == salonId);

            if (appointment == null)
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = "Appointment not found.",
                    Data = null
                };
            }

            return new ApiResponse<AppointmentResDto?>
            {
                Success = true,
                Message = "Appointment retrieved successfully.",
                Data = (await MapAppointmentsWithDetailsAsync(new List<Appointment> { appointment })).First()
            };
        }


        // CREATE APPOINTMENT
        public async Task<ApiResponse<AppointmentResDto>> CreateAsync(CreateAppointmentReqDto request)
        {
            int salonId = await GetSalonIdAsync();

            // 1. VALIDATE CUSTOMER DETAILS
            var customerResult = await GetCustomerDetailsAsync(salonId, request.CustomerId, request.CustomerName, request.CustomerPhone);

            if (!customerResult.Success)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = customerResult.Message,
                    Data = null
                };
            }

            // 2. VALIDATE SERVICE
            var service = await _context.Services.FirstOrDefaultAsync(s => s.ServiceId == request.ServiceId && s.SalonId == salonId && s.IsActive);

            if (service == null)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Service not found or inactive.",
                    Data = null
                };
            }

            // 3. VALIDATE STAFF
            var staff = await _context.StaffMembers.FirstOrDefaultAsync(s => s.StaffId == request.StaffId && s.SalonId == salonId && s.IsActive);

            if (staff == null)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Staff member not found or inactive.",
                    Data = null
                };
            }

            // 4. VALIDATE APPOINTMENT DATE AND TIME
            if (!IsValidDateTime(request.AppointmentDate, request.AppointmentTime))
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Invalid appointment date or time.",
                    Data = null
                };
            }

            if (request.Amount < 0 || service.DurationMinutes <= 0)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Invalid appointment amount or service duration.",
                    Data = null
                };
            }

            // 5. CHECK STAFF AVAILABILITY
            bool isAvailable = await IsStaffAvailableAsync(salonId, staff.StaffId, request.AppointmentDate, request.AppointmentTime, service.DurationMinutes);

            if (!isAvailable)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Staff already has an appointment during this time.",
                    Data = null
                };
            }

            // 6. FIND OR CREATE CUSTOMER
            Customer? customer = null;
            bool isNewCustomer = false;

            if (request.CustomerId.HasValue)
            {
                customer = await _context.Customers.FirstOrDefaultAsync(c => c.CustomerId == request.CustomerId.Value && c.SalonId == salonId && c.IsActive);
            }
            else
            {
                string phone = request.CustomerPhone!.Trim();

                customer = await _context.Customers.FirstOrDefaultAsync(c => c.SalonId == salonId && c.Phone == phone);

                if (customer == null)
                {
                    customer = new Customer
                    {
                        SalonId = salonId,
                        CustomerName = request.CustomerName!.Trim(),
                        Phone = phone,
                        Email = null,
                        CustomerType = "New",
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    isNewCustomer = true;
                }
            }

            // VALIDATE CUSTOMER
            if (customer == null)
            {
                return new ApiResponse<AppointmentResDto>
                {
                    Success = false,
                    Message = "Customer not found or inactive.",
                    Data = null
                };
            }

            // 7. CREATE CUSTOMER AND APPOINTMENT USING TRANSACTION
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // SAVE NEW CUSTOMER FIRST
                if (isNewCustomer)
                {
                    _context.Customers.Add(customer);
                    await _context.SaveChangesAsync();
                }

                if (customer.CustomerId <= 0)
                {
                    throw new InvalidOperationException("Customer could not be created or found.");
                }

                // CREATE APPOINTMENT
                var appointment = new Appointment
                {
                    BookingId = GenerateTemporaryBookingId(),
                    SalonId = salonId,

                    CustomerId = customer.CustomerId,
                    CustomerName = customer.CustomerName,
                    CustomerPhone = customer.Phone,

                    CustomerEmail = string.IsNullOrWhiteSpace(request.CustomerEmail)
                        ? customer.Email
                        : request.CustomerEmail.Trim(),

                    ServiceId = service.ServiceId,
                    StaffId = staff.StaffId,

                    AppointmentDate = request.AppointmentDate.Date,
                    AppointmentTime = request.AppointmentTime,

                    // Admin-entered amount is the original amount
                    OriginalAmount = request.Amount,
                    DiscountAmount = 0,
                    FinalAmount = request.Amount,
                    Amount = request.Amount,

                    Status = "Pending",
                    Notes = request.Notes?.Trim(),

                    CreatedAt = DateTime.UtcNow
                };

                _context.Appointments.Add(appointment);

                // APPLY COUPON IF PROVIDED
                if (!string.IsNullOrWhiteSpace(request.CouponCode))
                {
                    var couponResult = await _couponService.ApplyCouponToAppointmentAsync(salonId, request.CouponCode.Trim(), appointment);

                    if (!couponResult.Success)
                    {
                        await transaction.RollbackAsync();

                        return new ApiResponse<AppointmentResDto>
                        {
                            Success = false,
                            Message = couponResult.Message,
                            Data = null
                        };
                    }
                }

                // First save obtains the database-generated AppointmentId.
                await _context.SaveChangesAsync();

                // Generate and save the final BookingId before transaction commit.
                appointment.BookingId = GenerateBookingId(appointment);
                await _context.SaveChangesAsync();

                // COMMIT TRANSACTION
                await transaction.CommitAsync();

                appointment.Service = service;
                appointment.Staff = staff;

                // SEND BOOKING EMAILS TO OWNER AND CUSTOMER
                new Thread(async () =>
                {
                    try
                    {
                        await SendAppointmentBookingEmailsAsync(appointment, request.CouponCode);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Booking email error: {ex.Message}");
                    }
                }).Start();

                return new ApiResponse<AppointmentResDto>
                {
                    Success = true,
                    Message = "Appointment created successfully.",
                    Data = (await MapAppointmentsWithDetailsAsync(new List<Appointment> { appointment })).First()
                };
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();

                var errorMessage = ex.InnerException?.Message ?? ex.Message;
                Console.WriteLine("DATABASE ERROR: " + errorMessage);
                throw;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


        // UPDATE APPOINTMENT
        public async Task<ApiResponse<AppointmentResDto?>> UpdateAsync(int id, UpdateAppointmentReqDto request)
        {
            int salonId = await GetSalonIdAsync();

            var appointment = await _context.Appointments
                .Include(a => a.Service)
                .Include(a => a.Staff)
                .FirstOrDefaultAsync(a => a.AppointmentId == id && a.SalonId == salonId);

            if (appointment == null)
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = "Appointment not found.",
                    Data = null
                };
            }

            if (appointment.Status == "Cancelled" || appointment.Status == "Completed")
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = "Completed or cancelled appointments cannot be updated.",
                    Data = null
                };
            }


            // VALIDATE CUSTOMER
            var customerResult = await GetCustomerDetailsAsync(salonId, request.CustomerId, request.CustomerName, request.CustomerPhone);

            if (!customerResult.Success)
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = customerResult.Message,
                    Data = null
                };
            }

            // VALIDATE SERVICE
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.ServiceId == request.ServiceId && s.SalonId == salonId && s.IsActive);

            if (service == null)
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = "Service not found or inactive.",
                    Data = null
                };
            }

            // VALIDATE STAFF
            var staff = await _context.StaffMembers
                .FirstOrDefaultAsync(s => s.StaffId == request.StaffId && s.SalonId == salonId && s.IsActive);

            if (staff == null)
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = "Staff member not found or inactive.",
                    Data = null
                };
            }
            if (!IsValidEmail(request.CustomerEmail))
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = "Invalid customer email address.",
                    Data = null
                };
            }

            if (!IsValidDateTime(request.AppointmentDate, request.AppointmentTime))
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = "Invalid appointment date or time.",
                    Data = null
                };
            }

            if (request.Amount <= 0 || service.DurationMinutes <= 0)
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = "Invalid appointment amount or service duration.",
                    Data = null
                };
            }

            // CHECK STAFF AVAILABILITY
            bool isAvailable = await IsStaffAvailableAsync(salonId, staff.StaffId, request.AppointmentDate, request.AppointmentTime, service.DurationMinutes, id);

            if (!isAvailable)
            {
                return new ApiResponse<AppointmentResDto?>
                {
                    Success = false,
                    Message = "Staff already has an appointment during this time.",
                    Data = null
                };
            }

            appointment.CustomerId = request.CustomerId;
            appointment.CustomerName = customerResult.Name!;
            appointment.CustomerPhone = customerResult.Phone!;
            appointment.CustomerEmail = string.IsNullOrWhiteSpace(request.CustomerEmail) ? null : request.CustomerEmail.Trim();

            appointment.ServiceId = service.ServiceId;
            appointment.StaffId = staff.StaffId;
            appointment.AppointmentDate = request.AppointmentDate.Date;
            appointment.AppointmentTime = request.AppointmentTime;
            appointment.Amount = request.Amount;
            appointment.Notes = request.Notes?.Trim();

            await _context.SaveChangesAsync();

            appointment.Service = service;
            appointment.Staff = staff;

            return new ApiResponse<AppointmentResDto?>
            {
                Success = true,
                Message = "Appointment updated successfully.",
                Data = (await MapAppointmentsWithDetailsAsync(new List<Appointment> { appointment })).First()
            };
        }

        // UPDATE APPOINTMENT STATUS
        public async Task<ApiResponse<bool>> UpdateStatusAsync(int id, string status)
        {
            int salonId = await GetSalonIdAsync();

            if (!IsValidStatus(status))
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Invalid appointment status.",
                    Data = false
                };
            }

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == id && a.SalonId == salonId);

            if (appointment == null)
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Appointment not found.",
                    Data = false
                };
            }

            if (appointment.Status == "Cancelled" || appointment.Status == "Completed")
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Completed or cancelled appointments cannot change status.",
                    Data = false
                };
            }

            appointment.Status = ValidStatuses.First(s => s.Equals(status, StringComparison.OrdinalIgnoreCase));

            await _context.SaveChangesAsync();

            return new ApiResponse<bool>
            {
                Success = true,
                Message = "Appointment status updated successfully.",
                Data = true
            };
        }


        // CANCEL APPOINTMENT
        public async Task<ApiResponse<bool>> CancelAsync(int id)
        {
            int salonId = await GetSalonIdAsync();

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == id && a.SalonId == salonId);

            if (appointment == null)
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Appointment not found.",
                    Data = false
                };
            }

            if (appointment.Status == "Completed")
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Completed appointments cannot be cancelled.",
                    Data = false
                };
            }

            if (appointment.Status == "Cancelled")
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Appointment is already cancelled.",
                    Data = false
                };
            }

            appointment.Status = "Cancelled";

            await _context.SaveChangesAsync();

            return new ApiResponse<bool>
            {
                Success = true,
                Message = "Appointment cancelled successfully.",
                Data = true
            };
        }


        // GET AND VALIDATE CUSTOMER DETAILS
        private async Task<(bool Success, string Message, string? Name, string? Phone)> GetCustomerDetailsAsync(int salonId, int? customerId, string? customerName, string? customerPhone)
        {
            if (customerId.HasValue)
            {
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.CustomerId == customerId.Value && c.SalonId == salonId && c.IsActive);

                if (customer == null)
                {
                    return (false, "Customer not found or inactive.", null, null);
                }

                return (true, "Customer validated.", customer.CustomerName, customer.Phone);
            }

            if (string.IsNullOrWhiteSpace(customerName) || string.IsNullOrWhiteSpace(customerPhone))
            {
                return (false, "Customer name and phone number are required.", null, null);
            }

            string phone = customerPhone.Trim();

            if (phone.Length > 15)
            {
                return (false, "Customer phone number cannot exceed 15 characters.", null, null);
            }

            if (customerName.Trim().Length > 150)
            {
                return (false, "Customer name cannot exceed 150 characters.", null, null);
            }

            return (true, "Customer details validated.", customerName.Trim(), phone);
        }

        private static bool IsValidEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return true;

            return email.Length <= 254 && System.Net.Mail.MailAddress.TryCreate(email, out var address) && address.Address == email.Trim();
        }
        // CHECK STAFF APPOINTMENT OVERLAP
        private async Task<bool> IsStaffAvailableAsync(int salonId, int staffId, DateTime appointmentDate, TimeSpan appointmentTime, int durationMinutes, int? excludeAppointmentId = null)
        {
            DateTime newStart = appointmentDate.Date + appointmentTime;

            DateTime newEnd = newStart.AddMinutes(durationMinutes);

            if (newEnd.Date != appointmentDate.Date)
                return false;

            var existingAppointments = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Where(a => a.SalonId == salonId
                      && a.StaffId == staffId && a.AppointmentDate >= appointmentDate.Date && a.AppointmentDate < appointmentDate.Date.AddDays(1)
                      && a.Status != "Cancelled" && (!excludeAppointmentId.HasValue || a.AppointmentId != excludeAppointmentId.Value))
                .ToListAsync();


            foreach (var existing in existingAppointments)
            {
                DateTime existingStart = existing.AppointmentDate.Date + existing.AppointmentTime;

                DateTime existingEnd = existingStart.AddMinutes(existing.Service.DurationMinutes);

                bool overlaps = newStart < existingEnd && existingStart < newEnd;

                if (overlaps)
                    return false;
            }

            return true;
        }


        // VALIDATE DATE AND TIME
        private static bool IsValidDateTime(DateTime date, TimeSpan time)
        {
            return date != default && time >= TimeSpan.Zero && time < TimeSpan.FromDays(1);
        }

        // VALIDATE STATUS
        private static bool IsValidStatus(string? status)
        {
            return !string.IsNullOrWhiteSpace(status) && ValidStatuses.Any(s => s.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase));
        }


        // MAP ENTITY TO RESPONSE DTO
        private static AppointmentResDto MapAppointment(Appointment appointment)
        {
            return new AppointmentResDto
            {
                AppointmentId = appointment.AppointmentId,
                BookingId = appointment.BookingId,
                CustomerId = appointment.CustomerId,
                CustomerName = appointment.CustomerName,
                CustomerPhone = appointment.CustomerPhone,
                CustomerEmail = appointment.CustomerEmail,
                ServiceId = appointment.ServiceId,
                ServiceName = appointment.Service.ServiceName,
                StaffId = appointment.StaffId,
                StaffName = appointment.Staff.FullName,
                AppointmentDate = appointment.AppointmentDate,
                AppointmentTime = appointment.AppointmentTime,
                Amount = appointment.Amount,
                Status = appointment.Status,
                Notes = appointment.Notes,
                CreatedAt = appointment.CreatedAt
            };
        }

        // MAP APPOINTMENTS WITH COUPON AND PAYMENT DETAILS
        private async Task<List<AppointmentResDto>> MapAppointmentsWithDetailsAsync(List<Appointment> appointments)
        {
            if (appointments.Count == 0)
                return new List<AppointmentResDto>();

            var appointmentIds = appointments
                .Select(a => a.AppointmentId)
                .ToList();

            // 1. GET COUPON DETAILS
            var couponUsages = await _context.CouponUsages
                .AsNoTracking()
                .Include(c => c.Coupon)
                .Where(c => appointmentIds.Contains(c.AppointmentId))
                .ToListAsync();

            var couponDictionary = couponUsages
                .GroupBy(c => c.AppointmentId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(c => c.UsedAt).First()
                );

            // 2. GET PAYMENT DETAILS WITH REFUNDS
            var payments = await _context.Payments
                .AsNoTracking()
                .Include(p => p.Refunds)
                .Where(p =>
                    appointmentIds.Contains(p.AppointmentId) &&
                    p.Status != "Pending")
                .ToListAsync();

            // 3. CALCULATE NET AMOUNT PAID AFTER REFUNDS
            var paymentDictionary = payments
                .GroupBy(p => p.AppointmentId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(p =>
                    {
                        decimal totalRefunded = p.Refunds.Sum(r => r.RefundAmount);

                        return Math.Max(0, p.Amount - totalRefunded);
                    })
                );

            // 4. MAP APPOINTMENTS
            var result = appointments.Select(appointment =>
            {
                var dto = MapAppointment(appointment);

                // Appointment amount breakdown
                dto.OriginalAmount = appointment.OriginalAmount;
                dto.DiscountAmount = appointment.DiscountAmount;
                dto.FinalAmount = appointment.FinalAmount;

                // Coupon details
                if (couponDictionary.TryGetValue(
                    appointment.AppointmentId, out var couponUsage))
                {
                    dto.CouponCode = couponUsage.CouponCode;
                    dto.CouponDiscountType = couponUsage.Coupon.DiscountType;
                    dto.CouponDiscountValue = couponUsage.Coupon.DiscountValue;
                }

                // Payment details
                paymentDictionary.TryGetValue(
                    appointment.AppointmentId, out decimal amountPaid);

                dto.AmountPaid = amountPaid;

                dto.BalanceDue = Math.Max(
                    0,
                    dto.FinalAmount - dto.AmountPaid
                );

                return dto;

            }).ToList();

            return result;
        }
        private async Task SendAppointmentBookingEmailsAsync(Appointment appointment, string? couponCode = null)
        {
            string? ownerEmail = _configuration["SalonSettings:OwnerEmail"];

            string salonName = _configuration["SalonSettings:SalonName"]
                ?? "SalonSphere";

            string shortSalonName = _configuration["SalonSettings:ShortSalonName"]
                ?? salonName;

            string supportPhone = _configuration["SalonSettings:SupportPhone"]
                ?? "Not available";

            string salonAddress = _configuration["SalonSettings:Address"]
                ?? "Not available";

            string supportEmail = _configuration["SalonSettings:SupportEmail"]
                ?? "Not available";

            string customerEmail = appointment.CustomerEmail ?? "";

            string customerName = appointment.CustomerName ?? "Valued Customer";
            string customerPhone = appointment.CustomerPhone ?? "Not provided";

            string serviceName = appointment.Service?.ServiceName
                ?? "Not available";

            string staffName = appointment.Staff?.FullName
                ?? "Any Available Stylist";

            string notes = string.IsNullOrWhiteSpace(appointment.Notes)
                ? "No additional notes"
                : appointment.Notes;

            string formattedDate = appointment.AppointmentDate.ToString("dd MMM yyyy");

            string formattedTime = DateTime.Today
                .Add(appointment.AppointmentTime)
                .ToString("hh:mm tt");

            // HTML encode dynamic values.
            string safeSalonName = System.Net.WebUtility.HtmlEncode(salonName);
            string safeShortSalonName = System.Net.WebUtility.HtmlEncode(shortSalonName);
            string safeCustomerName = System.Net.WebUtility.HtmlEncode(customerName);
            string safeCustomerPhone = System.Net.WebUtility.HtmlEncode(customerPhone);
            string safeCustomerEmail = System.Net.WebUtility.HtmlEncode(
                string.IsNullOrWhiteSpace(customerEmail) ? "Not provided" : customerEmail);
            string safeServiceName = System.Net.WebUtility.HtmlEncode(serviceName);
            string safeStaffName = System.Net.WebUtility.HtmlEncode(staffName);
            string safeNotes = System.Net.WebUtility.HtmlEncode(notes);
            string safeAddress = System.Net.WebUtility.HtmlEncode(salonAddress);
            string safeSupportPhone = System.Net.WebUtility.HtmlEncode(supportPhone);
            string safeSupportEmail = System.Net.WebUtility.HtmlEncode(supportEmail);
            string safeStatus = System.Net.WebUtility.HtmlEncode(appointment.Status ?? "Pending");

            // =========================================
            // BOOKING AMOUNT & COUPON BREAKDOWN
            // =========================================

            // Old appointments ke liye fallback
            decimal serviceAmount =
                appointment.OriginalAmount > 0
                    ? appointment.OriginalAmount
                    : appointment.Amount;

            decimal finalAmount =
                appointment.FinalAmount > 0
                    ? appointment.FinalAmount
                    : appointment.Amount;

            decimal discountAmount = appointment.DiscountAmount;

            string safeCouponCode = System.Net.WebUtility.HtmlEncode(couponCode?.Trim() ?? "");

            // Service Amount row
            string amountDetailsHtml = $@"
                                        <tr>
                                            <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                                Service Amount
                                            </td>
                                            <td style='padding:12px 8px;border-bottom:1px solid #eee;
                                                       color:#172b4d;'>
                                                &#8377;{serviceAmount:N2}
                                            </td>
                                        </tr>";

            // Coupon Code row - only if coupon applied
            if (!string.IsNullOrWhiteSpace(couponCode))
            {
                amountDetailsHtml += $@"
                                        <tr>
                                            <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                                Coupon Code
                                            </td>
                                            <td style='padding:12px 8px;border-bottom:1px solid #eee;
                                                       color:#16803c;font-weight:bold;'>
                                                {safeCouponCode}
                                            </td>
                                        </tr>";
            }

            // Discount row - only if discount applied
            if (discountAmount > 0)
            {
                amountDetailsHtml += $@"
                                        <tr>
                                            <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                                Discount
                                            </td>
                                            <td style='padding:12px 8px;border-bottom:1px solid #eee;
                                                       color:#16803c;font-weight:bold;'>
                                                - &#8377;{discountAmount:N2}
                                            </td>
                                        </tr>";
            }

            // Final Booking Amount
            amountDetailsHtml += $@"
                                        <tr>
                                            <td style='padding:12px 8px;border-bottom:1px solid #eee;
                                                       color:#172b4d;font-weight:bold;'>
                                                Final Booking Amount
                                            </td>
                                            <td style='padding:12px 8px;border-bottom:1px solid #eee;
                                                       color:#172b4d;font-weight:bold;'>
                                                &#8377;{finalAmount:N2}
                                            </td>
                                        </tr>";

            // Owner and customer email subjects.
            string ownerSubject = $"New Appointment Booking - {appointment.BookingId}";

            string customerSubject = $"Appointment Booking Received - {appointment.BookingId}";

            // Booking status based message.
            string customerMessage = string.Equals(appointment.Status, "Confirmed", StringComparison.OrdinalIgnoreCase)
                ? "Your appointment has been confirmed successfully. We look forward to welcoming you!"
                : "We have received your appointment request. Our team will review it and update you shortly.";

            string ownerMessage = "A new appointment has been booked. Please review the booking details below in your salon dashboard.";

            // Generic professional email template.
            string emailBody = $@"
                        <!DOCTYPE html>
                        <html>
                        <head>
                            <meta charset='UTF-8'>
                            <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                        </head>

                        <body style='margin:0;padding:20px;background:#f4f6f9;
                                     font-family:Arial,Helvetica,sans-serif;color:#263247;'>

                        <div style='max-width:620px;margin:auto;background:#ffffff;
                                    border:1px solid #e5e7eb;border-radius:12px;overflow:hidden;'>

                            <!-- Header -->
                            <div style='background:#172b4d;padding:28px 24px;text-align:center;'>
                                <h1 style='margin:0;color:#ffffff;font-size:25px;'>
                                    {safeSalonName}
                                </h1>

                                <p style='margin:10px 0 0;color:#d4af70;font-size:13px;
                                          letter-spacing:1px;'>
                                    BEAUTY • CARE • CONFIDENCE
                                </p>
                            </div>

                            <!-- Email Content -->
                            <div style='padding:28px 25px 15px;'>

                                <h2 style='margin:0 0 15px;color:#172b4d;font-size:22px;'>
                                    New Appointment Booking
                                </h2>

                                <p style='font-size:14px;line-height:1.7;color:#555;'>
                                    Hello,
                                    <br><br>
                                    {ownerMessage}
                                </p>

                                <h3 style='color:#b18b4a;font-size:17px;
                                           border-bottom:2px solid #c9a96e;
                                           padding-bottom:10px;'>
                                    Appointment Details
                                </h3>

                                <table style='width:100%;border-collapse:collapse;font-size:14px;'>

                                    <tr>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;
                                                   color:#777;width:42%;'>
                                            Booking ID
                                        </td>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;
                                                   color:#172b4d;font-weight:bold;'>
                                            {System.Net.WebUtility.HtmlEncode(appointment.BookingId)}
                                        </td>
                                    </tr>

                                    <tr>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                            Customer Name
                                        </td>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;'>
                                            {safeCustomerName}
                                        </td>
                                    </tr>

                                    <tr>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                            Phone
                                        </td>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;'>
                                            {safeCustomerPhone}
                                        </td>
                                    </tr>

                                    <tr>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                            Email
                                        </td>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;'>
                                            {safeCustomerEmail}
                                        </td>
                                    </tr>

                                    <tr>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                            Service
                                        </td>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;'>
                                            {safeServiceName}
                                        </td>
                                    </tr>

                                    <tr>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                            Stylist
                                        </td>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;'>
                                            {safeStaffName}
                                        </td>
                                    </tr>

                                    <tr>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                            Date
                                        </td>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;'>
                                            {formattedDate}
                                        </td>
                                    </tr>

                                    <tr>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;color:#777;'>
                                            Time
                                        </td>
                                        <td style='padding:12px 8px;border-bottom:1px solid #eee;'>
                                            {formattedTime}
                                        </td>
                                    </tr>

                                   {amountDetailsHtml}

                                    <tr>
                                        <td style='padding:12px 8px;color:#777;'>
                                            Status
                                        </td>
                                        <td style='padding:12px 8px;color:#b18b4a;font-weight:bold;'>
                                            {safeStatus}
                                        </td>
                                    </tr>

                                </table>

                                <!-- Additional Notes -->
                                <div style='margin-top:20px;padding:15px;
                                            background:#f8f9fb;border-radius:8px;'>

                                    <h4 style='margin:0 0 8px;color:#172b4d;'>
                                        Additional Notes
                                    </h4>

                                    <p style='margin:0;font-size:13px;line-height:1.6;color:#666;'>
                                        {safeNotes}
                                    </p>
                                </div>

                                <p style='margin-top:25px;font-size:14px;
                                          line-height:1.7;color:#555;'>
                                    Please review and manage this appointment in your
                                    {safeShortSalonName} dashboard.
                                </p>

                            </div>

                            <!-- Contact Footer -->
                            <div style='margin:0 25px;padding:20px 0 24px;
                                        border-top:2px solid #d4af37;text-align:center;'>

                                <p style='margin:0 0 10px;color:#a07814;font-size:14px;
                                          font-weight:bold;'>
                                    CONTACT / HELPLINE
                                </p>

                                <p style='margin:0 0 10px;font-size:13px;line-height:1.8;color:#505050;'>
                                    Phone:
                                    <a href='tel:{safeSupportPhone}'
                                       style='color:#505050;text-decoration:none;'>{safeSupportPhone}</a>
                                    &nbsp; | &nbsp;
                                    Email:
                                    <a href='mailto:{safeSupportEmail}'
                                       style='color:#505050;text-decoration:none;'>{safeSupportEmail}</a>
                                </p>

                                <p style='margin:0 0 8px;font-size:12px;color:#777777;'>
                                    {safeAddress}
                                </p>

                                <p style='margin:0;font-size:12px;color:#777777;'>
                                    Thank you for choosing {safeShortSalonName}!
                                </p>
                            </div>

                        </div>
                        </body>
                        </html>";

            // 1. SEND EMAIL TO OWNER
            if (!string.IsNullOrWhiteSpace(ownerEmail))
            {
                try
                {
                    await _emailService.SendEmailAsync(ownerEmail, ownerSubject, emailBody);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Owner booking email failed: {ex.Message}");
                }
            }

            // 2. SEND EMAIL TO CUSTOMER IF AVAILABLE
            if (!string.IsNullOrWhiteSpace(customerEmail))
            {
                try
                {
                    string customerEmailBody = emailBody
                        .Replace("New Appointment Booking", "Your Appointment Details")
                        .Replace(ownerMessage, System.Net.WebUtility.HtmlEncode(customerMessage))
                        .Replace("Hello,", $"Hello {safeCustomerName},")
                        .Replace($"Please review and manage this appointment in your {safeShortSalonName} dashboard.", "If you have any questions or need to make changes to your appointment, please contact us.");

                    await _emailService.SendEmailAsync(customerEmail, customerSubject, customerEmailBody);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Customer booking email failed: {ex.Message}");
                }
            }
        }
    }
}
