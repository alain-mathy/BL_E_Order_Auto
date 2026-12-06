using BL_E_Order_Auto.Shared.DTOs.PickupPoints;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PickupPointsController : ControllerBase
    {
        private readonly IPickupPointService _pickupPointService;

        public PickupPointsController(IPickupPointService pickupPointService)
        {
            _pickupPointService = pickupPointService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<PickupPointDto>>> GetAll([FromQuery] bool onlyActive = false)
        {
            var points = await _pickupPointService.GetAllAsync(onlyActive);
            return Ok(points);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<PickupPointDto>> GetById(int id)
        {
            var point = await _pickupPointService.GetByIdAsync(id);
            return point is null ? NotFound() : Ok(point);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PickupPointDto>> Create([FromBody] CreatePickupPointDto dto)
        {
            var created = await _pickupPointService.CreateAsync(dto);
            if (created is null)
                return BadRequest("Unable to create pickup point.");

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdatePickupPointDto dto)
        {
            bool updated = await _pickupPointService.UpdateAsync(id, dto);
            return updated ? NoContent() : NotFound();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            bool deleted = await _pickupPointService.DeleteAsync(id);
            return deleted ? NoContent() : NotFound();
        }

        [HttpPost("timeslots")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<TimeSlotDto>> AddTimeSlot([FromBody] CreateTimeSlotDto dto)
        {
            var created = await _pickupPointService.AddTimeSlotAsync(dto);
            if (created is null)
                return BadRequest("Unable to add time slot. It may already exist for this store.");

            return Ok(created);
        }

        [HttpDelete("timeslots/{timeSlotId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteTimeSlot(int timeSlotId)
        {
            bool deleted = await _pickupPointService.DeleteTimeSlotAsync(timeSlotId);
            return deleted ? NoContent() : NotFound();
        }

        [HttpGet("{id:int}/availability")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<TimeSlotAvailabilityDto>>> GetSlotAvailability(int id, [FromQuery] DateTime date)
        {
            var availability = await _pickupPointService.GetSlotAvailabilityAsync(id, date);
            return Ok(availability);
        }
    }
}
