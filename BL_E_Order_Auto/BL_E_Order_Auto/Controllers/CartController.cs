using BL_E_Order_Auto.Shared.DTOs.Cart;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Customer")]
    public class CartController : ControllerBase
    {
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }

        [HttpGet]
        public async Task<ActionResult<CartDto>> GetCart()
        {
            var cart = await _cartService.GetCurrentCartAsync();
            return Ok(cart);
        }

        [HttpPost("items")]
        public async Task<IActionResult> AddItem([FromBody] AddToCartDto dto)
        {
            bool added = await _cartService.AddItemAsync(dto);
            return added ? Ok() : BadRequest("Unable to add item to cart. Check available stock.");
        }

        [HttpPut("items/{cartItemId:int}")]
        public async Task<IActionResult> UpdateItemQuantity(int cartItemId, [FromBody] UpdateCartItemDto dto)
        {
            bool updated = await _cartService.UpdateItemQuantityAsync(cartItemId, dto.Quantity);
            return updated ? NoContent() : BadRequest("Unable to update cart item quantity.");
        }

        [HttpDelete("items/{cartItemId:int}")]
        public async Task<IActionResult> RemoveItem(int cartItemId)
        {
            bool removed = await _cartService.RemoveItemAsync(cartItemId);
            return removed ? NoContent() : NotFound();
        }

        [HttpDelete]
        public async Task<IActionResult> ClearCart()
        {
            await _cartService.ClearCartAsync();
            return NoContent();
        }
    }
}
