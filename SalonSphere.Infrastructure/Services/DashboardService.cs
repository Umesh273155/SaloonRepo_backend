

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SalonSphere.Application.DTOs.Dashboard;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Infrastructure.Data;

namespace SalonSphere.Infrastructure.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public DashboardService(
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

        // CHECK SUCCESSFUL PAYMENT STATUS
        private static bool IsRevenuePaymentStatus(string status)
        {
            return status == "Paid" ||
                   status == "PartiallyPaid" ||
                   status == "PartiallyRefunded";
        }

        // GET COMPLETE DASHBOARD DATA
        public async Task<ApiResponse<DashboardResponseDto>> GetDashboardAsync(
            string period)
        {
            int salonId = await GetSalonIdAsync();

            // 1. SUMMARY

            var totalRevenue = await _context.Payments
                .Where(p =>
                    p.SalonId == salonId &&
                    (p.Status == "Paid" ||
                     p.Status == "PartiallyPaid" ||
                     p.Status == "PartiallyRefunded"))
                .Select(p =>
                    p.Amount -
                    (p.Refunds.Sum(r =>
                        (decimal?)r.RefundAmount) ?? 0m))
                .SumAsync();

            var totalAppointments = await _context.Appointments
                .CountAsync(a => a.SalonId == salonId);

            var totalCustomers = await _context.Customers
                .CountAsync(c =>
                    c.SalonId == salonId &&
                    c.IsActive);

            var activeStaff = await _context.StaffMembers
                .CountAsync(s =>
                    s.SalonId == salonId &&
                    s.IsActive);

            var summary = new DashboardSummaryDto
            {
                TotalRevenue = totalRevenue,
                TotalAppointments = totalAppointments,
                TotalCustomers = totalCustomers,
                ActiveStaff = activeStaff
            };

            // 2. REVENUE CHART DATE RANGE

            period = (period ?? "month").ToLowerInvariant();

            DateTime today = DateTime.UtcNow.Date;

            DateTime startDate;
            DateTime endDate;

            switch (period)
            {
                case "week":

                    int daysFromMonday =
                        ((int)today.DayOfWeek + 6) % 7;

                    startDate = today.AddDays(-daysFromMonday);
                    endDate = startDate.AddDays(7);

                    break;

                case "year":

                    startDate = new DateTime(today.Year, 1, 1);
                    endDate = startDate.AddYears(1);

                    break;

                case "month":

                default:

                    period = "month";

                    startDate = new DateTime(
                        today.Year,
                        today.Month,
                        1);

                    endDate = startDate.AddMonths(1);

                    break;
            }

            // 3. FETCH REVENUE WITH REFUNDS
            // Paid + PartiallyPaid + PartiallyRefunded

            var paymentRecords = await _context.Payments
                .Where(p =>
                    p.SalonId == salonId &&
                    (p.Status == "Paid" ||
                     p.Status == "PartiallyPaid" ||
                     p.Status == "PartiallyRefunded") &&
                    (p.PaymentDate ?? p.CreatedAt) >= startDate &&
                    (p.PaymentDate ?? p.CreatedAt) < endDate)
                .Select(p => new
                {
                    PaymentDate = p.PaymentDate ?? p.CreatedAt,

                    NetAmount = p.Amount -
                        (p.Refunds.Sum(r =>
                            (decimal?)r.RefundAmount) ?? 0m)
                })
                .ToListAsync();

            // 4. GROUP REVENUE DATE-WISE

            var groupedRevenue = paymentRecords
                .GroupBy(p =>
                    period == "year"
                        ? new DateTime(
                            p.PaymentDate.Year,
                            p.PaymentDate.Month,
                            1)
                        : p.PaymentDate.Date)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(x => x.NetAmount));

            // 5. GENERATE CHART DATA

            var revenue = new List<RevenueChartDto>();

            if (period == "year")
            {
                for (int month = 1; month <= 12; month++)
                {
                    var date = new DateTime(
                        today.Year,
                        month,
                        1);

                    revenue.Add(new RevenueChartDto
                    {
                        Date = date,
                        Revenue = groupedRevenue.GetValueOrDefault(
                            date, 0m)
                    });
                }
            }
            else
            {
                int totalDays = (endDate - startDate).Days;

                for (int day = 0; day < totalDays; day++)
                {
                    var date = startDate.AddDays(day);

                    revenue.Add(new RevenueChartDto
                    {
                        Date = date,
                        Revenue = groupedRevenue.GetValueOrDefault(
                            date, 0m)
                    });
                }
            }

            // 6. POPULAR SERVICES

            var popularServices = await _context.Appointments
                .Where(a =>
                    a.SalonId == salonId &&
                    a.Status != "Cancelled")
                .GroupBy(a => new
                {
                    a.ServiceId,
                    a.Service.ServiceName
                })
                .Select(g => new PopularServiceDto
                {
                    ServiceId = g.Key.ServiceId,
                    ServiceName = g.Key.ServiceName,
                    AppointmentCount = g.Count()
                })
                .OrderByDescending(s => s.AppointmentCount)
                .Take(4)
                .ToListAsync();

            int maxServiceCount = popularServices
                .Select(s => s.AppointmentCount)
                .DefaultIfEmpty(0)
                .Max();

            foreach (var service in popularServices)
            {
                service.Percentage = maxServiceCount > 0
                    ? Math.Round(
                        service.AppointmentCount * 100m /
                        maxServiceCount,
                        2)
                    : 0;
            }

            // 7. RECENT APPOINTMENTS

            var recentAppointments = await _context.Appointments
                .Where(a => a.SalonId == salonId)
                .OrderByDescending(a => a.CreatedAt)
                .Take(5)
                .Select(a => new RecentAppointmentDto
                {
                    AppointmentId = a.AppointmentId,
                    CustomerName = a.CustomerName,
                    ServiceName = a.Service.ServiceName,
                    StaffName = a.Staff.FullName,
                    AppointmentDate = a.AppointmentDate,
                    AppointmentTime = a.AppointmentTime,
                    Amount = a.FinalAmount,
                    Status = a.Status
                })
                .ToListAsync();

            // 8. FINAL RESPONSE

            var response = new DashboardResponseDto
            {
                Summary = summary,
                Revenue = revenue,
                PopularServices = popularServices,
                RecentAppointments = recentAppointments
            };

            return new ApiResponse<DashboardResponseDto>
            {
                Success = true,
                Message = "Successfully dashboard data fetched.",
                Data = response
            };
        }
    }
}
