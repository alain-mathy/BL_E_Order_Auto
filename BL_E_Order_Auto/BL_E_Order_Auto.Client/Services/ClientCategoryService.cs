using BL_E_Order_Auto.Shared.DTOs.Category;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientCategoryService : ICategoryService
    {
        private readonly HttpClient _httpClient;

        public ClientCategoryService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<CategoryDto>> GetAllAsync(bool onlyActive = false)
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<CategoryDto>>($"api/categories?onlyActive={onlyActive}")
                   ?? Enumerable.Empty<CategoryDto>();
        }

        public async Task<CategoryDto?> GetByIdAsync(int id)
        {
            var response = await _httpClient.GetAsync($"api/categories/{id}");
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<CategoryDto>();
        }

        public async Task<CategoryDto?> CreateAsync(CreateCategoryDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/categories", dto);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<CategoryDto>();
        }

        public async Task<bool> UpdateAsync(int id, UpdateCategoryDto dto)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/categories/{id}", dto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/categories/{id}");
            return response.IsSuccessStatusCode;
        }
    }
}
