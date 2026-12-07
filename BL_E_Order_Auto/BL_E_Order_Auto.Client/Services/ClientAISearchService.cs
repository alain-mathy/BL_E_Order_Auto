using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientAiSearchService : IAISearchService
    {
        private readonly HttpClient _httpClient;

        public ClientAiSearchService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<ProductDto>> SearchProductsWithAiAsync(string query)
        {
            string encoded = Uri.EscapeDataString(query ?? string.Empty);
            return await _httpClient.GetFromJsonAsync<IEnumerable<ProductDto>>($"api/products/ai-search?query={encoded}")
                   ?? Enumerable.Empty<ProductDto>();
        }
    }
}
