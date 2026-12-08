using BL_E_Order_Auto.Shared.DTOs.Delivery;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DeliveryController : ControllerBase
    {
        private readonly IDeliveryService _deliveryService;

        public DeliveryController(IDeliveryService deliveryService)
        {
            _deliveryService = deliveryService;
        }

        [HttpGet("tiers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<DeliveryTierDto>>> GetAllTiers()
        {
            return Ok(await _deliveryService.GetAllTiersAsync());
        }

        [HttpPost("tiers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<DeliveryTierDto>> CreateTier([FromBody] CreateDeliveryTierDto dto)
        {
            var created = await _deliveryService.CreateTierAsync(dto);
            return created is null ? BadRequest("Invalid delivery tier range.") : Ok(created);
        }

        [HttpPatch("tiers/{id:int}/toggle")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleTierActive(int id)
        {
            return await _deliveryService.ToggleTierActiveAsync(id) ? NoContent() : NotFound();
        }

        [HttpDelete("tiers/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteTier(int id)
        {
            return await _deliveryService.DeleteTierAsync(id) ? NoContent() : NotFound();
        }

        [HttpGet("quote")]
        [AllowAnonymous]
        public async Task<ActionResult<DeliveryQuoteDto>> GetDeliveryQuote([FromQuery] decimal amount)
        {
            return Ok(await _deliveryService.CalculateDeliveryFeeAsync(amount));
        }
    }
}
