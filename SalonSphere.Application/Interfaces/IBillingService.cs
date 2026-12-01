
using SalonSphere.Application.DTOs.Billing;
using SalonSphere.Application.Helper;

namespace SalonSphere.Application.Interfaces
{
    public interface IBillingService
    {
        // GET ALL PAYMENTS
        Task<ApiResponse<List<PaymentResDto>>> GetAllAsync(string? search,string? status,string? paymentMethod,DateTime? fromDate,DateTime? toDate);

        // GET PAYMENT BY ID
        Task<ApiResponse<PaymentResDto?>> GetByIdAsync(int id);

        // CREATE PAYMENT
        Task<ApiResponse<PaymentResDto>> CreateAsync(CreatePaymentReqDto request);

        // UPDATE PAYMENT
        Task<ApiResponse<PaymentResDto?>> UpdateAsync(int id,UpdatePaymentReqDto request);

        // REFUND PAYMENT
        Task<ApiResponse<PaymentResDto?>> RefundAsync(int id,RefundPaymentReqDto request);

        // BILLING SUMMARY
        Task<ApiResponse<BillingSummaryResDto>> GetSummaryAsync(DateTime? fromDate,DateTime? toDate);
    }
}
