using BL_E_Order_Auto.Shared.DTOs.Promotion;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientPromotionService : IPromotionService
    {
        private readonly HttpClient _httpClient;

        public ClientPromotionService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<PromotionDto>> GetAllAsync(bool onlyCurrentlyValid = false)
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<PromotionDto>>($"api/promotions?onlyCurrentlyValid={onlyCurrentlyValid}")
                   ?? Enumerable.Empty<PromotionDto>();
        }

        public async Task<PromotionDto?> GetByIdAsync(int id)
        {
            var response = await _httpClient.GetAsync($"api/promotions/{id}");
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<PromotionDto>();
        }

        public async Task<PromotionDto?> CreateAsync(CreatePromotionDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/promotions", dto);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<PromotionDto>();
        }

        public async Task<bool> UpdateAsync(int id, UpdatePromotionDto dto)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/promotions/{id}", dto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/promotions/{id}");
            return response.IsSuccessStatusCode;
        }
    }
}
