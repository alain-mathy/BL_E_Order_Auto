using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientWishlistService : IWishlistService
    {
        private readonly HttpClient _httpClient;

        public ClientWishlistService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<ProductDto>> GetMyWishlistProductsAsync()
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<ProductDto>>("api/wishlist")
                   ?? Enumerable.Empty<ProductDto>();
        }

        public async Task<HashSet<int>> GetMyWishlistProductIdsAsync()
        {
            return await _httpClient.GetFromJsonAsync<HashSet<int>>("api/wishlist/ids")
                   ?? new HashSet<int>();
        }

        public async Task<bool> ToggleProductAsync(int productId)
        {
            var response = await _httpClient.PostAsync($"api/wishlist/toggle/{productId}", null);
            if (!response.IsSuccessStatusCode)
                return false;

            return await response.Content.ReadFromJsonAsync<bool>();
        }

        public async Task<bool> RemoveProductAsync(int productId)
        {
            var response = await _httpClient.DeleteAsync($"api/wishlist/{productId}");
            return response.IsSuccessStatusCode;
        }
    }
}
