
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalonSphere.Application.DTOs.Offers;
using SalonSphere.Application.Interfaces;

namespace SalonSphere.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OffersController : ControllerBase
    {
        private readonly IOfferService _offerService;

        public OffersController(IOfferService offerService)
        {
            _offerService = offerService;
        }

        // GET: api/Offers
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var response = await _offerService.GetAllAsync();
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [HttpDelete("{offerId:int}")]
        public async Task<IActionResult> Delete(int offerId)
        {
            var response = await _offerService.DeleteAsync(offerId);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }

        // GET: api/Offers/5
        [HttpGet("{offerId:int}")]
        public async Task<IActionResult> GetById(int offerId)
        {
            var response = await _offerService.GetByIdAsync(offerId);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }

        // POST: api/Offers
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOfferReqDto request)
        {
            var response = await _offerService.CreateAsync(request);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }

        // PUT: api/Offers/5
        [HttpPut("{offerId:int}")]
        public async Task<IActionResult> Update(int offerId,[FromBody] UpdateOfferReqDto request)
        {
            var response = await _offerService.UpdateAsync(offerId,request);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }

        // PATCH: api/Offers/5/status?isActive=false
        [HttpPatch("{offerId:int}/status")]
        public async Task<IActionResult> UpdateStatus(int offerId,[FromQuery] bool isActive)
        {
            var response = await _offerService.UpdateStatusAsync(offerId,isActive);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }

        // PATCH: api/Offers/5/publish?isPublished=true
        [HttpPatch("{offerId:int}/publish")]
        public async Task<IActionResult> UpdatePublishStatus(int offerId,[FromQuery] bool isPublished)
        {
            var response = await _offerService.UpdatePublishStatusAsync(offerId,isPublished);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }

        [HttpPost("send-campaign")]
        public async Task<IActionResult> SendCampaign([FromBody] SendOfferCampaignReqDto request)
        {
            var response = await _offerService.SendCampaignAsync(request);
            return Ok(response);
        }

        [HttpGet("{offerId:int}/campaign-history")]
        public async Task<IActionResult> GetCampaignHistory(int offerId)
        {
            var response = await _offerService.GetCampaignHistoryAsync(offerId);
            return Ok(response);
        }

    }
}
