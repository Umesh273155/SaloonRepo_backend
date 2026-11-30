using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.Customers;
using SalonSphere.Application.Interfaces;

namespace SalonSphere.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CustomerController : ControllerBase
    {
        private readonly ICustomerService _customerService;

        public CustomerController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        // GET: api/Customer
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? search,[FromQuery] string? status,[FromQuery] string? type)
        {
            try
            {
                var response = await _customerService.GetAllAsync(
                    search, status, type);

                if (!response.Success)
                    return BadRequest(response);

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

        // GET: api/Customer/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var response = await _customerService.GetByIdAsync(id);

                if (!response.Success)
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

        // POST: api/Customer
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCustomerReqDto request)
        {
            try
            {
                var response = await _customerService.CreateAsync(request);

                if (!response.Success)
                    return BadRequest(response);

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

        // PUT: api/Customer/1
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id,[FromBody] UpdateCustomerReqDto request)
        {
            try
            {
                var response = await _customerService.UpdateAsync(id, request);

                if (!response.Success)
                {
                    if (response.Message == "Customer not found.")
                        return NotFound(response);

                    return BadRequest(response);
                }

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

        // PATCH: api/Customer/1/status
        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id,[FromBody] UpdateStatusReqDto request)
        {
            try
            {
                var response = await _customerService.UpdateStatusAsync(
                    id, request.IsActive);

                if (!response.Success)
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

        // DELETE: api/Customer/1
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var response = await _customerService.DeleteAsync(id);

                if (!response.Success)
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
    }


}
