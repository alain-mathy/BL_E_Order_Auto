using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly IReviewService _reviewService;

        public ReviewsController(IReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpGet("product/{productId:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<ProductReviewsSummaryDto>> GetProductReviews(int productId)
        {
            return Ok(await _reviewService.GetProductReviewsAsync(productId));
        }

        [HttpPost]
        [Authorize]
        public async Task<ActionResult<ProductReviewDto>> SubmitReview([FromBody] CreateProductReviewDto dto)
        {
            var created = await _reviewService.SubmitReviewAsync(dto);
            return created is null
                ? BadRequest("You must have purchased this product and not yet reviewed it.")
                : Ok(created);
        }

        [HttpDelete("{reviewId:int}")]
        [Authorize]
        public async Task<IActionResult> DeleteReview(int reviewId)
        {
            return await _reviewService.DeleteReviewAsync(reviewId) ? NoContent() : Forbid();
        }
    }
}
