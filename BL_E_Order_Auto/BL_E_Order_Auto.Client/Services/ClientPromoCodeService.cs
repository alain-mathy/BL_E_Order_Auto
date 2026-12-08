using BL_E_Order_Auto.Shared.DTOs.PromoCode;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Globalization;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientPromoCodeService : IPromoCodeService
    {
        private readonly HttpClient _httpClient;

        public ClientPromoCodeService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<PromoCodeDto>> GetAllAsync()
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<PromoCodeDto>>("api/promocodes")
                   ?? Enumerable.Empty<PromoCodeDto>();
        }

        public async Task<PromoCodeDto?> CreateAsync(CreatePromoCodeDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/promocodes", dto);
            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<PromoCodeDto>()
                : null;
        }

        public async Task<bool> ToggleActiveAsync(int id)
        {
            var response = await _httpClient.PatchAsync($"api/promocodes/{id}/toggle", null);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/promocodes/{id}");
            return response.IsSuccessStatusCode;
        }

        public async Task<PromoCodeValidationResultDto> ValidateCodeAsync(string code, decimal cartTotalInclVat)
        {
            string encodedCode = Uri.EscapeDataString(code ?? string.Empty);
            string formattedTotal = cartTotalInclVat.ToString(CultureInfo.InvariantCulture);

            return await _httpClient.GetFromJsonAsync<PromoCodeValidationResultDto>(
                       $"api/promocodes/validate?code={encodedCode}&cartTotal={formattedTotal}")
                   ?? new PromoCodeValidationResultDto { IsValid = false, Message = "Validation failed." };
        }
    }
}
