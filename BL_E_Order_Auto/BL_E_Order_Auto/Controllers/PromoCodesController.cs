using BL_E_Order_Auto.Shared.DTOs.PromoCode;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PromoCodesController : ControllerBase
    {
        private readonly IPromoCodeService _promoCodeService;

        public PromoCodesController(IPromoCodeService promoCodeService)
        {
            _promoCodeService = promoCodeService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<PromoCodeDto>>> GetAll()
        {
            return Ok(await _promoCodeService.GetAllAsync());
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PromoCodeDto>> Create([FromBody] CreatePromoCodeDto dto)
        {
            var created = await _promoCodeService.CreateAsync(dto);
            return created is null ? BadRequest("Unable to create promo code (duplicate or invalid discount).") : Ok(created);
        }

        [HttpPatch("{id:int}/toggle")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleActive(int id)
        {
            return await _promoCodeService.ToggleActiveAsync(id) ? NoContent() : NotFound();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            return await _promoCodeService.DeleteAsync(id) ? NoContent() : NotFound();
        }

        [HttpGet("validate")]
        [Authorize]
        public async Task<ActionResult<PromoCodeValidationResultDto>> Validate([FromQuery] string code, [FromQuery] decimal cartTotal)
        {
            return Ok(await _promoCodeService.ValidateCodeAsync(code, cartTotal));
        }
    }
}
