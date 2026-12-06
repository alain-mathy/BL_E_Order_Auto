using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class WishlistController : ControllerBase
    {
        private readonly IWishlistService _wishlistService;

        public WishlistController(IWishlistService wishlistService)
        {
            _wishlistService = wishlistService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetMyWishlist()
        {
            var products = await _wishlistService.GetMyWishlistProductsAsync();
            return Ok(products);
        }

        [HttpGet("ids")]
        public async Task<ActionResult<HashSet<int>>> GetMyWishlistIds()
        {
            var ids = await _wishlistService.GetMyWishlistProductIdsAsync();
            return Ok(ids);
        }

        [HttpPost("toggle/{productId:int}")]
        public async Task<ActionResult<bool>> ToggleProduct(int productId)
        {
            bool isNowInWishlist = await _wishlistService.ToggleProductAsync(productId);
            return Ok(isNowInWishlist);
        }

        [HttpDelete("{productId:int}")]
        public async Task<IActionResult> RemoveProduct(int productId)
        {
            bool removed = await _wishlistService.RemoveProductAsync(productId);
            return removed ? NoContent() : NotFound();
        }
    }
}
