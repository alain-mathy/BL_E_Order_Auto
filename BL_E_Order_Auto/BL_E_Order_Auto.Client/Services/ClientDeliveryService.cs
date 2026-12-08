using BL_E_Order_Auto.Shared.DTOs.Delivery;
using BL_E_Order_Auto.Shared.DTOs.Orders;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Globalization;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientDeliveryService : IDeliveryService
    {
        private readonly HttpClient _httpClient;

        public ClientDeliveryService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<DeliveryTierDto>> GetAllTiersAsync()
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<DeliveryTierDto>>("api/delivery/tiers")
                   ?? Enumerable.Empty<DeliveryTierDto>();
        }

        public async Task<DeliveryTierDto?> CreateTierAsync(CreateDeliveryTierDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/delivery/tiers", dto);
            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<DeliveryTierDto>()
                : null;
        }

        public async Task<bool> ToggleTierActiveAsync(int id)
        {
            var response = await _httpClient.PatchAsync($"api/delivery/tiers/{id}/toggle", null);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteTierAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/delivery/tiers/{id}");
            return response.IsSuccessStatusCode;
        }

        public async Task<DeliveryQuoteDto> CalculateDeliveryFeeAsync(decimal orderAmountInclVat)
        {
            string formatted = orderAmountInclVat.ToString(CultureInfo.InvariantCulture);
            return await _httpClient.GetFromJsonAsync<DeliveryQuoteDto>($"api/delivery/quote?amount={formatted}")
                   ?? new DeliveryQuoteDto { DeliveryFee = orderAmountInclVat >= 50m ? 0m : 5.95m };
        }

        public async Task<ReorderResultDto> ReorderAsync(int orderId)
        {
            var response = await _httpClient.PostAsync($"api/orders/{orderId}/reorder", null);
            if (!response.IsSuccessStatusCode)
                return new ReorderResultDto { Success = false };

            return await response.Content.ReadFromJsonAsync<ReorderResultDto>()
                   ?? new ReorderResultDto { Success = false };
        }

    }
}