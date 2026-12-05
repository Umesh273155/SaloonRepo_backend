
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalonSphere.Application.DTOs.Coupons;
using SalonSphere.Application.Interfaces;

namespace SalonSphere.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CouponController : ControllerBase
    {
        private readonly ICouponService _couponService;

        public CouponController(ICouponService couponService)
        {
            _couponService = couponService;
        }

        // ADMIN - GET ALL COUPONS
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var response = await _couponService.GetAllAsync();

            return StatusCode(response.Success ? 200 : 400,response);
        }

        // ADMIN - GET COUPON BY ID
        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var response = await _couponService.GetByIdAsync(id);

            return StatusCode(response.Success ? 200 : 404,response);
        }

        // ADMIN - CREATE COUPON
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCouponRequestDto request)
        {
            var response = await _couponService.CreateAsync(request);

            if (!response.Success)
                return BadRequest(response);

            return CreatedAtAction(nameof(GetById),new { id = response.Data?.CouponId },response);
        }

        // ADMIN - UPDATE COUPON
        [Authorize]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id,[FromBody] UpdateCouponRequestDto request)
        {
            var response = await _couponService.UpdateAsync(id, request);

            return StatusCode(response.Success ? 200 : 404,response);
        }

        // ADMIN - ACTIVATE / DEACTIVATE COUPON
        [Authorize]
        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id,[FromQuery] bool isActive)
        {
            var response = await _couponService.UpdateStatusAsync(id,isActive);

            return StatusCode(response.Success ? 200 : 404,response);
        }

        // PUBLIC - GET ACTIVE COUPONS
        [AllowAnonymous]
        [HttpGet("active")]
        public async Task<IActionResult> GetActiveCoupons()
        {
            var response = await _couponService.GetActiveCouponsAsync();

            return StatusCode(response.Success ? 200 : 400,response);
        }

        // PUBLIC - VALIDATE COUPON
        [AllowAnonymous]
        [HttpPost("validate")]
        public async Task<IActionResult> ValidateCoupon([FromBody] ValidateCouponRequestDto request)
        {
            var response = await _couponService.ValidateCouponAsync(request);

            return StatusCode(response.Success ? 200 : 400,response);
        }
    }
}
