using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientProductService : IProductService
    {
        private readonly HttpClient _httpClient;

        public ClientProductService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<ProductDto>> GetAllAsync(int? categoryId = null, bool onlyAvailable = false, bool onlyPromotions = false)
        {
            var queryParams = new List<string>
        {
            $"onlyAvailable={onlyAvailable}",
            $"onlyPromotions={onlyPromotions}"
        };

            if (categoryId.HasValue)
            {
                queryParams.Add($"categoryId={categoryId.Value}");
            }

            string url = $"api/products?{string.Join("&", queryParams)}";
            return await _httpClient.GetFromJsonAsync<IEnumerable<ProductDto>>(url)
                   ?? Enumerable.Empty<ProductDto>();
        }

        public async Task<ProductDto?> GetByIdAsync(int id)
        {
            var response = await _httpClient.GetAsync($"api/products/{id}");
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<ProductDto>();
        }

        public async Task<ProductDto?> CreateAsync(CreateProductDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/products", dto);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<ProductDto>();
        }

        public async Task<bool> UpdateAsync(int id, UpdateProductDto dto)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/products/{id}", dto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/products/{id}");
            return response.IsSuccessStatusCode;
        }
    }
}
