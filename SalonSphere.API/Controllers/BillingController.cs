
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalonSphere.Application.DTOs.Billing;
using SalonSphere.Application.Interfaces;

namespace SalonSphere.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class BillingController : ControllerBase
    {
        private readonly IBillingService _billingService;

        public BillingController(IBillingService billingService)
        {
            _billingService = billingService;
        }

        // GET: api/Billing
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? search,[FromQuery] string? status,[FromQuery] string? paymentMethod,[FromQuery] DateTime? fromDate,[FromQuery] DateTime? toDate)
        {
            try
            {
                var response = await _billingService.GetAllAsync(search,status,paymentMethod,fromDate,toDate);

                return response.Success? Ok(response): BadRequest(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        // GET: api/Billing/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var response = await _billingService.GetByIdAsync(id);

                if (!response.Success)
                    return BadRequest(response);

                if (response.Data == null)
                    return NotFound(response);

                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        // POST: api/Billing
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePaymentReqDto request)
        {
            try
            {
                var response = await _billingService.CreateAsync(request);

                return response.Success? Ok(response): BadRequest(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        // PUT: api/Billing/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id,[FromBody] UpdatePaymentReqDto request)
        {
            try
            {
                var response = await _billingService.UpdateAsync(id, request);

                if (!response.Success)
                    return BadRequest(response);

                if (response.Data == null)
                    return NotFound(response);

                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        // POST: api/Billing/5/refund
        [HttpPost("{id:int}/refund")]
        public async Task<IActionResult> Refund(int id,[FromBody] RefundPaymentReqDto request)
        {
            try
            {
                var response = await _billingService.RefundAsync(id, request);

                if (!response.Success)
                    return BadRequest(response);

                if (response.Data == null)
                    return NotFound(response);

                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        // GET: api/Billing/summary
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary([FromQuery] DateTime? fromDate,[FromQuery] DateTime? toDate)
        {
            try
            {
                var response = await _billingService.GetSummaryAsync(fromDate,toDate);

                return response.Success? Ok(response): BadRequest(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }
    }
}
