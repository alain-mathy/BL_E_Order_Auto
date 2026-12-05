using BL_E_Order_Auto.Shared.DTOs.Promotion;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PromotionsController : ControllerBase
    {
        private readonly IPromotionService _promotionService;

        public PromotionsController(IPromotionService promotionService)
        {
            _promotionService = promotionService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<PromotionDto>>> GetAll([FromQuery] bool onlyCurrentlyValid = false)
        {
            var promotions = await _promotionService.GetAllAsync(onlyCurrentlyValid);
            return Ok(promotions);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<PromotionDto>> GetById(int id)
        {
            var promotion = await _promotionService.GetByIdAsync(id);
            return promotion is null ? NotFound() : Ok(promotion);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PromotionDto>> Create([FromBody] CreatePromotionDto dto)
        {
            var created = await _promotionService.CreateAsync(dto);
            if (created is null)
                return BadRequest("Unable to create promotion. Verify dates and product ID.");

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdatePromotionDto dto)
        {
            bool updated = await _promotionService.UpdateAsync(id, dto);
            return updated ? NoContent() : BadRequest("Unable to update promotion.");
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            bool deleted = await _promotionService.DeleteAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}
