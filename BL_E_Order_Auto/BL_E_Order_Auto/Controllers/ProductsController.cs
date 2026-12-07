using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly IAISearchService _aiSearchService;

        public ProductsController(IProductService productService, IAISearchService aiSearchService)
        {
            _productService = productService;
            _aiSearchService = aiSearchService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll(
            [FromQuery] int? categoryId = null,
            [FromQuery] bool onlyAvailable = false,
            [FromQuery] bool onlyPromotions = false)
        {
            var products = await _productService.GetAllAsync(categoryId, onlyAvailable, onlyPromotions);
            return Ok(products);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<ActionResult<ProductDto>> GetById(int id)
        {
            var product = await _productService.GetByIdAsync(id);
            return product is null ? NotFound() : Ok(product);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductDto dto)
        {
            var created = await _productService.CreateAsync(dto);
            if (created is null)
                return BadRequest("Unable to create product. Check category and unit/pack pricing options.");

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
        {
            bool updated = await _productService.UpdateAsync(id, dto);
            return updated ? NoContent() : BadRequest("Unable to update product.");
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            bool deleted = await _productService.DeleteAsync(id);
            return deleted ? NoContent() : NotFound();
        }

        [HttpGet("ai-search")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<ProductDto>>> AiSearch([FromQuery] string query)
        {
            var results = await _aiSearchService.SearchProductsWithAiAsync(query);
            return Ok(results);
        }

    }
}
