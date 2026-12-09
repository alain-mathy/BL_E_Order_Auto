using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientReviewService : IReviewService
    {
        private readonly HttpClient _httpClient;

        public ClientReviewService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<ProductReviewsSummaryDto> GetProductReviewsAsync(int productId)
        {
            return await _httpClient.GetFromJsonAsync<ProductReviewsSummaryDto>($"api/reviews/product/{productId}")
                   ?? new ProductReviewsSummaryDto();
        }

        public async Task<ProductReviewDto?> SubmitReviewAsync(CreateProductReviewDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/reviews", dto);
            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<ProductReviewDto>()
                : null;
        }

        public async Task<bool> DeleteReviewAsync(int reviewId)
        {
            var response = await _httpClient.DeleteAsync($"api/reviews/{reviewId}");
            return response.IsSuccessStatusCode;
        }
    }
}
