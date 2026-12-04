using BL_E_Order_Auto.Shared.DTOs.User;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientUserService : IUserService
    {
        private readonly HttpClient _httpClient;

        public ClientUserService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<UserDto>> GetAllAsync()
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<UserDto>>("api/users")
                   ?? Enumerable.Empty<UserDto>();
        }

        public async Task<UserDto?> GetByIdAsync(int id)
        {
            var response = await _httpClient.GetAsync($"api/users/{id}");
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<UserDto>();
        }

        public async Task<UserDto?> GetByEmailAsync(string email)
        {
            var response = await _httpClient.GetAsync($"api/users/by-email/{Uri.EscapeDataString(email)}");
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<UserDto>();
        }

        public async Task<bool> UpdateAsync(int id, UpdateUserDto dto)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/users/{id}", dto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/users/{id}");
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> ChangePasswordAsync(int id, ChangePasswordDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync($"api/users/{id}/change-password", dto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/users/reset-password", dto);
            return response.IsSuccessStatusCode;
        }

        public async Task<UserDto?> GetCurrentProfileAsync()
        {
            var response = await _httpClient.GetAsync("api/users/me");
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<UserDto>();
        }

    }
}
