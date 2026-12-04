
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SalonSphere.Application.DTOs.Contacts;
using SalonSphere.Application.Interfaces;

namespace SalonSphere.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ContactController : ControllerBase
    {
        private readonly IContactService _contactService;

        public ContactController(IContactService contactService)
        {
            _contactService = contactService;
        }

        [HttpPost("submit")]
        [AllowAnonymous]
        [EnableRateLimiting("ContactPolicy")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> SubmitInquiry([FromBody] CreateContactInquiryDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "Please provide valid contact details.",
                    Errors = ModelState.Where(x => x.Value?.Errors.Count > 0)
                        .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e => e.ErrorMessage).ToArray())
                });
            }

            var response = await _contactService.SubmitInquiryAsync(request);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
    }
}
