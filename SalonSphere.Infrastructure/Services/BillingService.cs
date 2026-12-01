
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SalonSphere.Application.DTOs.Billing;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.Security.Claims;

namespace SalonSphere.Infrastructure.Services
{
    public class BillingService : IBillingService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private static readonly string[] ValidPaymentMethods =
        {
            "Cash",
            "UPI",
            "Card",
            "Bank Transfer"
        };

        private static readonly string[] ValidStatuses =
        {
            "Pending",
            "Paid",
            "PartiallyPaid",
            "PartiallyRefunded",
            "Refunded"
        };

        public BillingService(ApplicationDbContext context,IHttpContextAccessor httpContextAccessor)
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

        // VALIDATE PAYMENT METHOD
        private static bool IsValidPaymentMethod(string? method)
        {
            return !string.IsNullOrWhiteSpace(method) &&
                ValidPaymentMethods.Any(m =>
                    m.Equals(
                        method.Trim(),
                        StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizePaymentMethod(string method)
        {
            return ValidPaymentMethods.First(m =>
                m.Equals(
                    method.Trim(),
                    StringComparison.OrdinalIgnoreCase));
        }

        // VALIDATE PAYMENT STATUS
        private static bool IsValidStatus(string? status)
        {
            return !string.IsNullOrWhiteSpace(status) &&
                ValidStatuses.Any(s =>
                    s.Equals(
                        status.Trim(),
                        StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizeStatus(string status)
        {
            return ValidStatuses.First(s =>
                s.Equals(
                    status.Trim(),
                    StringComparison.OrdinalIgnoreCase));
        }

        // GET TOTAL REFUNDED AMOUNT
        private async Task<decimal> GetTotalRefundedAsync(int paymentId)
        {
            return await _context.Refunds
                .Where(r => r.PaymentId == paymentId)
                .SumAsync(r => (decimal?)r.RefundAmount) ?? 0;
        }

        // GET PAYMENT QUERY
        private IQueryable<Payment> GetPaymentQuery(int salonId)
        {
            return _context.Payments
                .AsNoTracking()
                .Include(p => p.Appointment)
                    .ThenInclude(a => a.Service)
                .Include(p => p.Customer)
                .Include(p => p.Refunds)
                .Where(p => p.SalonId == salonId);
        }

        // MAP PAYMENT ENTITY TO DTO
        private static PaymentResDto MapPayment(Payment payment)
        {
            decimal totalRefunded = payment.Refunds
                .GroupBy(r => r.RefundId)
                .Select(g => g.First().RefundAmount)
                .Sum();

            return new PaymentResDto
            {
                PaymentId = payment.PaymentId,
                AppointmentId = payment.AppointmentId,
                CustomerId = payment.CustomerId,

                CustomerName = payment.Customer?.CustomerName
                    ?? payment.Appointment.CustomerName,

                CustomerPhone = payment.Customer?.Phone
                    ?? payment.Appointment.CustomerPhone,

                ServiceName = payment.Appointment.Service.ServiceName,

                InvoiceNumber = payment.InvoiceNumber,
                AppointmentAmount = payment.Appointment.Amount,
                Amount = payment.Amount,
                TotalRefunded = totalRefunded,
                NetAmount = payment.Amount - totalRefunded,

                PaymentMethod = payment.PaymentMethod,
                Status = payment.Status,
                PaymentDate = payment.PaymentDate,
                Notes = payment.Notes,
                CreatedAt = payment.CreatedAt
            };
        }

        // GENERATE INVOICE NUMBER
        private static string GenerateInvoiceNumber(int salonId)
        {
            return $"SS-{salonId}-{DateTime.UtcNow:yyyyMMddHHmmssfff}-" +
                Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        }

        // CALCULATE APPOINTMENT OUTSTANDING AMOUNT
        private async Task<decimal> GetOutstandingAmountAsync(int salonId,int appointmentId,int? excludePaymentId = null)
        {
            var payments = await _context.Payments
                .Where(p =>
                    p.SalonId == salonId &&
                    p.AppointmentId == appointmentId &&
                    (!excludePaymentId.HasValue ||
                     p.PaymentId != excludePaymentId.Value))
                .Select(p => new
                {
                    p.Amount,
                    p.Status,
                    Refunded = p.Refunds.Sum(
                        r => (decimal?)r.RefundAmount) ?? 0
                })
                .ToListAsync();

            var appointmentAmount = await _context.Appointments
                .Where(a =>
                    a.AppointmentId == appointmentId &&
                    a.SalonId == salonId)
                .Select(a => a.Amount)
                .FirstOrDefaultAsync();

            // Received payments: Paid + PartiallyPaid
            decimal receivedPayments = payments
                .Where(p =>
                    p.Status == "Paid" ||
                    p.Status == "PartiallyPaid" ||
                    p.Status == "PartiallyRefunded" ||
                    p.Status == "Refunded")
                .Sum(p => p.Amount - p.Refunded);

            // Pending payment amounts are reserved against outstanding.
            decimal pendingPayments = payments
                .Where(p => p.Status == "Pending")
                .Sum(p => p.Amount);

            return appointmentAmount -
                receivedPayments -
                pendingPayments;
        }

        // GET ALL PAYMENTS
        public async Task<ApiResponse<List<PaymentResDto>>> GetAllAsync(string? search,string? status,string? paymentMethod,DateTime? fromDate,DateTime? toDate)
        {
            int salonId = await GetSalonIdAsync();

            if (fromDate.HasValue &&
                toDate.HasValue &&
                fromDate.Value.Date > toDate.Value.Date)
            {
                return new ApiResponse<List<PaymentResDto>>
                {
                    Success = false,
                    Message = "From date cannot be greater than to date.",
                    Data = new List<PaymentResDto>()
                };
            }

            var query = GetPaymentQuery(salonId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(p =>
                    p.InvoiceNumber.Contains(search) ||
                    p.Appointment.CustomerName.Contains(search) ||
                    p.Appointment.CustomerPhone.Contains(search) ||
                    (p.Customer != null &&
                     p.Customer.CustomerName.Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                if (!IsValidStatus(status))
                {
                    return new ApiResponse<List<PaymentResDto>>
                    {
                        Success = false,
                        Message = "Invalid payment status.",
                        Data = new List<PaymentResDto>()
                    };
                }

                string normalizedStatus = NormalizeStatus(status);

                query = query.Where(p => p.Status == normalizedStatus);
            }

            if (!string.IsNullOrWhiteSpace(paymentMethod) &&
                paymentMethod != "All")
            {
                if (!IsValidPaymentMethod(paymentMethod))
                {
                    return new ApiResponse<List<PaymentResDto>>
                    {
                        Success = false,
                        Message = "Invalid payment method.",
                        Data = new List<PaymentResDto>()
                    };
                }

                string normalizedMethod =
                    NormalizePaymentMethod(paymentMethod);

                query = query.Where(
                    p => p.PaymentMethod == normalizedMethod);
            }

            if (fromDate.HasValue)
            {
                var startDate = fromDate.Value.Date;
                query = query.Where(p => p.CreatedAt >= startDate);
            }

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1);
                query = query.Where(p => p.CreatedAt < endDate);
            }

            var payments = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var result = payments.Select(MapPayment).ToList();

            return new ApiResponse<List<PaymentResDto>>
            {
                Success = true,
                Message = result.Count > 0
                    ? "Payments retrieved successfully."
                    : "No payments found.",
                Data = result
            };
        }

        // GET PAYMENT BY ID
        public async Task<ApiResponse<PaymentResDto?>> GetByIdAsync(int id)
        {
            int salonId = await GetSalonIdAsync();

            var payment = await GetPaymentQuery(salonId)
                .FirstOrDefaultAsync(p => p.PaymentId == id);

            if (payment == null)
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Payment not found.",
                    Data = null
                };
            }

            return new ApiResponse<PaymentResDto?>
            {
                Success = true,
                Message = "Payment retrieved successfully.",
                Data = MapPayment(payment)
            };
        }

        // CREATE PAYMENT
        public async Task<ApiResponse<PaymentResDto>> CreateAsync(CreatePaymentReqDto request)
        {
            int salonId = await GetSalonIdAsync();

            if (request.Amount <= 0)
            {
                return new ApiResponse<PaymentResDto>
                {
                    Success = false,
                    Message = "Payment amount must be greater than zero.",
                    Data = null
                };
            }

            if (!IsValidPaymentMethod(request.PaymentMethod))
            {
                return new ApiResponse<PaymentResDto>
                {
                    Success = false,
                    Message = "Invalid payment method.",
                    Data = null
                };
            }

            if (!IsValidStatus(request.Status))
            {
                return new ApiResponse<PaymentResDto>
                {
                    Success = false,
                    Message = "Invalid payment status.",
                    Data = null
                };
            }

            string normalizedStatus = NormalizeStatus(request.Status);

            // Refund statuses cannot be manually selected during creation.
            if (normalizedStatus == "PartiallyRefunded" ||
                normalizedStatus == "Refunded")
            {
                return new ApiResponse<PaymentResDto>
                {
                    Success = false,
                    Message = "Refund statuses can only be set through refund processing.",
                    Data = null
                };
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Lock appointment row until transaction completes.
                var appointment = await _context.Appointments
                    .FromSqlInterpolated($@"
                        SELECT * FROM Appointments
                        WHERE AppointmentId = {request.AppointmentId}
                        AND SalonId = {salonId}
                        FOR UPDATE")
                    .Include(a => a.Service)
                    .Include(a => a.Customer)
                    .FirstOrDefaultAsync();

                if (appointment == null)
                {
                    await transaction.RollbackAsync();

                    return new ApiResponse<PaymentResDto>
                    {
                        Success = false,
                        Message = "Appointment not found.",
                        Data = null
                    };
                }

                if (appointment.Status == "Cancelled")
                {
                    await transaction.RollbackAsync();

                    return new ApiResponse<PaymentResDto>
                    {
                        Success = false,
                        Message = "Payment cannot be created for cancelled appointment.",
                        Data = null
                    };
                }

                decimal outstanding = await GetOutstandingAmountAsync(
                    salonId,
                    appointment.AppointmentId);

                if (request.Amount > outstanding)
                {
                    await transaction.RollbackAsync();

                    return new ApiResponse<PaymentResDto>
                    {
                        Success = false,
                        Message = $"Payment exceeds outstanding amount. Remaining amount: {outstanding}.",
                        Data = null
                    };
                }

                var payment = new Payment
                {
                    SalonId = salonId,
                    AppointmentId = appointment.AppointmentId,
                    CustomerId = appointment.CustomerId,
                    InvoiceNumber = GenerateInvoiceNumber(salonId),
                    Amount = request.Amount,
                    PaymentMethod = NormalizePaymentMethod(
                        request.PaymentMethod),
                    Status = normalizedStatus,

                    // Both Paid and PartiallyPaid represent received money.
                    PaymentDate = normalizedStatus == "Pending"
                        ? null
                        : DateTime.UtcNow,

                    Notes = request.Notes?.Trim(),
                    CreatedAt = DateTime.UtcNow
                };

                _context.Payments.Add(payment);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                payment.Appointment = appointment;
                payment.Customer = appointment.Customer;
                payment.Refunds = new List<Refund>();

                return new ApiResponse<PaymentResDto>
                {
                    Success = true,
                    Message = "Payment created successfully.",
                    Data = MapPayment(payment)
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // UPDATE PAYMENT
        public async Task<ApiResponse<PaymentResDto?>> UpdateAsync(int id,UpdatePaymentReqDto request)
        {
            int salonId = await GetSalonIdAsync();

            if (request.Amount <= 0)
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Payment amount must be greater than zero.",
                    Data = null
                };
            }

            if (!IsValidPaymentMethod(request.PaymentMethod))
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Invalid payment method.",
                    Data = null
                };
            }

            if (!IsValidStatus(request.Status))
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Invalid payment status.",
                    Data = null
                };
            }

            string normalizedStatus = NormalizeStatus(request.Status);

            // Refund statuses must be handled only through RefundAsync.
            if (normalizedStatus == "PartiallyRefunded" ||
                normalizedStatus == "Refunded")
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Refund statuses cannot be manually assigned.",
                    Data = null
                };
            }

            var payment = await _context.Payments
                .Include(p => p.Appointment)
                    .ThenInclude(a => a.Service)
                .Include(p => p.Customer)
                .Include(p => p.Refunds)
                .FirstOrDefaultAsync(p =>
                    p.PaymentId == id &&
                    p.SalonId == salonId);

            if (payment == null)
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Payment not found.",
                    Data = null
                };
            }

            // Only Pending payments can be updated.
            if (payment.Status != "Pending")
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Only pending payments can be updated.",
                    Data = null
                };
            }

            decimal outstanding = await GetOutstandingAmountAsync(
                salonId,
                payment.AppointmentId,
                payment.PaymentId);

            if (request.Amount > outstanding)
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = $"Payment exceeds outstanding amount. Remaining amount: {outstanding}.",
                    Data = null
                };
            }

            payment.Amount = request.Amount;

            payment.PaymentMethod = NormalizePaymentMethod(
                request.PaymentMethod);

            payment.Status = normalizedStatus;

            payment.PaymentDate = normalizedStatus == "Pending"
                ? null
                : DateTime.UtcNow;

            payment.Notes = request.Notes?.Trim();
            payment.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<PaymentResDto?>
            {
                Success = true,
                Message = "Payment updated successfully.",
                Data = MapPayment(payment)
            };
        }

        // REFUND PAYMENT
        public async Task<ApiResponse<PaymentResDto?>> RefundAsync(int id,RefundPaymentReqDto request)
        {
            int salonId = await GetSalonIdAsync();

            if (request.RefundAmount <= 0)
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Refund amount must be greater than zero.",
                    Data = null
                };
            }

            var payment = await _context.Payments
                .Include(p => p.Appointment)
                    .ThenInclude(a => a.Service)
                .Include(p => p.Customer)
                .Include(p => p.Refunds)
                .FirstOrDefaultAsync(p =>
                    p.PaymentId == id &&
                    p.SalonId == salonId);

            if (payment == null)
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Payment not found.",
                    Data = null
                };
            }

            if (payment.Status != "Paid" &&
                payment.Status != "PartiallyRefunded")
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = "Only paid payments can be refunded.",
                    Data = null
                };
            }

            decimal totalRefunded = payment.Refunds
                .Sum(r => r.RefundAmount);

            decimal refundableAmount = payment.Amount - totalRefunded;

            if (request.RefundAmount > refundableAmount)
            {
                return new ApiResponse<PaymentResDto?>
                {
                    Success = false,
                    Message = $"Refund exceeds refundable amount. Available amount: {refundableAmount}.",
                    Data = null
                };
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var refund = new Refund
                {
                    SalonId = salonId,
                    PaymentId = payment.PaymentId,
                    RefundAmount = request.RefundAmount,
                    Reason = request.Reason?.Trim(),
                    RefundDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Refunds.Add(refund);

                totalRefunded += request.RefundAmount;

                payment.Status = totalRefunded == payment.Amount
                    ? "Refunded"
                    : "PartiallyRefunded";

                payment.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return new ApiResponse<PaymentResDto?>
                {
                    Success = true,
                    Message = "Refund recorded successfully.",
                    Data = MapPayment(payment)
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // BILLING SUMMARY
        public async Task<ApiResponse<BillingSummaryResDto>> GetSummaryAsync(DateTime? fromDate,DateTime? toDate)
        {
            int salonId = await GetSalonIdAsync();

            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            {
                return new ApiResponse<BillingSummaryResDto>
                {
                    Success = false,
                    Message = "From date cannot be greater than to date.",
                    Data = new BillingSummaryResDto()
                };
            }

            var query = _context.Payments
                .AsNoTracking()
                .Where(p => p.SalonId == salonId);

            if (fromDate.HasValue)
            {
                var startDate = fromDate.Value.Date;
                query = query.Where(p => p.CreatedAt >= startDate);
            }

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1);
                query = query.Where(p => p.CreatedAt < endDate);
            }

            var payments = await query
                .Select(p => new
                {
                    p.Amount,
                    p.Status,
                    TotalRefunded = p.Refunds.Sum(
                        r => (decimal?)r.RefundAmount) ?? 0
                })
                .ToListAsync();

            // PartiallyPaid amounts are also received revenue.
            decimal totalRevenue = payments
                .Where(p =>
                    p.Status == "Paid" ||
                    p.Status == "PartiallyPaid" ||
                    p.Status == "PartiallyRefunded" ||
                    p.Status == "Refunded")
                .Sum(p => p.Amount);

            decimal totalRefunds = payments
                .Sum(p => p.TotalRefunded);

            var summary = new BillingSummaryResDto
            {
                TotalRevenue = totalRevenue,
                TotalRefunds = totalRefunds,
                NetRevenue = totalRevenue - totalRefunds,

                PendingAmount = payments
                    .Where(p => p.Status == "Pending")
                    .Sum(p => p.Amount),

                TotalPayments = payments.Count,

                PaidPayments = payments.Count(p =>
                    p.Status == "Paid"),

                PendingPayments = payments.Count(p =>
                    p.Status == "Pending"),

                RefundedPayments = payments.Count(p =>
                    p.Status == "Refunded" ||
                    p.Status == "PartiallyRefunded")
            };

            return new ApiResponse<BillingSummaryResDto>
            {
                Success = true,
                Message = "Billing summary retrieved successfully.",
                Data = summary
            };
        }
    }
}
