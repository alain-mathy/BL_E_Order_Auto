using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class ImagesController : ControllerBase
    {
        private readonly IImageUploadService _imageUploadService;
        private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        public ImagesController(IImageUploadService imageUploadService)
        {
            _imageUploadService = imageUploadService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<string>>> List([FromQuery] string folder = "Products")
        {
            var images = await _imageUploadService.ListImagesAsync(folder);
            return Ok(images);
        }

        [HttpPost("upload")]
        public async Task<ActionResult<string>> Upload(IFormFile file, [FromQuery] string folder)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file selected.");

            if (file.Length > MaxFileSizeBytes)
                return BadRequest("File size cannot exceed 5 MB.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return BadRequest("Invalid file type. Allowed formats: JPG, PNG, WEBP.");

            try
            {
                await using var stream = file.OpenReadStream();
                var imageUrl = await _imageUploadService.UploadImageAsync(stream, file.FileName, file.ContentType, folder);
                return Ok(imageUrl);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }

        }
    }
}
