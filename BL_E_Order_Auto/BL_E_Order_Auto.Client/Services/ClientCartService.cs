using BL_E_Order_Auto.Shared.DTOs.Cart;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientCartService : ICartService
    {
        private readonly HttpClient _httpClient;

        public int CurrentItemCount { get; private set; }
        public event Action? OnCartUpdated;

        public ClientCartService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<CartDto> GetCurrentCartAsync()
        {
            var cart = await _httpClient.GetFromJsonAsync<CartDto>("api/cart") ?? new CartDto();
            CurrentItemCount = cart.Items.Count;
            OnCartUpdated?.Invoke();
            return cart;
        }

        public async Task<bool> AddItemAsync(AddToCartDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/cart/items", dto);
            if (!response.IsSuccessStatusCode)
                return false;

            await GetCurrentCartAsync();
            return true;
        }

        public async Task<bool> UpdateItemQuantityAsync(int cartItemId, int quantity)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/cart/items/{cartItemId}", new UpdateCartItemDto { Quantity = quantity });
            if (!response.IsSuccessStatusCode)
                return false;

            await GetCurrentCartAsync();
            return true;
        }

        public async Task<bool> RemoveItemAsync(int cartItemId)
        {
            var response = await _httpClient.DeleteAsync($"api/cart/items/{cartItemId}");
            if (!response.IsSuccessStatusCode)
                return false;

            await GetCurrentCartAsync();
            return true;
        }

        public async Task<bool> ClearCartAsync()
        {
            var response = await _httpClient.DeleteAsync("api/cart");
            if (!response.IsSuccessStatusCode)
                return false;

            CurrentItemCount = 0;
            OnCartUpdated?.Invoke();
            return true;
        }
    }
}
