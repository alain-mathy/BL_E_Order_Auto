using BL_E_Order_Auto.Shared.DTOs.Orders;
using BL_E_Order_Auto.Shared.Enums;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientOrderService : IOrderService
    {
        private readonly HttpClient _httpClient;

        public ClientOrderService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<OrderDto?> PlaceOrderAsync(CreateOrderDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/orders", dto);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<OrderDto>();
        }

        public async Task<StripeCheckoutSessionResponseDto?> CreateStripeCheckoutSessionAsync(CreateOrderDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/orders/checkout/stripe", dto);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<StripeCheckoutSessionResponseDto>();
        }

        public async Task<OrderDto?> ConfirmStripePaymentAsync(string sessionId)
        {
            var response = await _httpClient.PostAsync($"api/orders/checkout/stripe/confirm?sessionId={Uri.EscapeDataString(sessionId)}", null);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<OrderDto>();
        }

        public async Task<IEnumerable<OrderDto>> GetMyOrdersAsync()
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<OrderDto>>("api/orders/my")
                   ?? Enumerable.Empty<OrderDto>();
        }

        public async Task<IEnumerable<OrderDto>> GetAllOrdersAsync()
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<OrderDto>>("api/orders")
                   ?? Enumerable.Empty<OrderDto>();
        }

        public async Task<OrderDto?> GetOrderByIdAsync(int id)
        {
            var response = await _httpClient.GetAsync($"api/orders/{id}");
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<OrderDto>();
        }

        public async Task<bool> UpdateOrderStatusAsync(int id, OrderStatus status)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/orders/{id}/status", new UpdateOrderStatusDto { Status = status });
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> CancelUnpaidOrderAsync(int orderId)
        {
            var response = await _httpClient.PostAsync($"api/orders/checkout/stripe/cancel?orderId={orderId}", null);
            return response.IsSuccessStatusCode;
        }

        public async Task<byte[]?> GenerateOrderPdfAsync(int orderId)
        {
            var response = await _httpClient.GetAsync($"api/orders/{orderId}/pdf");
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadAsByteArrayAsync();
        }

        public async Task<bool> SendOrderReceiptByEmailAsync(int orderId)
        {
            var response = await _httpClient.PostAsync($"api/orders/{orderId}/send-email", null);
            return response.IsSuccessStatusCode;
        }

        public async Task<ReorderResultDto> ReorderAsync(int orderId)
        {
            var response = await _httpClient.PostAsync($"api/orders/{orderId}/reorder", null);
            if (!response.IsSuccessStatusCode)
                return new ReorderResultDto { Success = false };

            return await response.Content.ReadFromJsonAsync<ReorderResultDto>()
                   ?? new ReorderResultDto { Success = false };
        }

        public async Task<bool> CancelMyOrderAsync(int orderId)
        {
            var response = await _httpClient.PostAsync($"api/orders/{orderId}/cancel", null);
            return response.IsSuccessStatusCode;
        }

        public async Task<byte[]?> GeneratePickingListPdfAsync(int orderId)
        {
            var response = await _httpClient.GetAsync($"api/orders/{orderId}/picking-list");
            return response.IsSuccessStatusCode
                ? await response.Content.ReadAsByteArrayAsync()
                : null;
        }

        public async Task<byte[]?> GenerateDailyPickingListPdfAsync(DateTime date)
        {
            var response = await _httpClient.GetAsync($"api/orders/daily-picking-list?date={date:yyyy-MM-dd}");
            return response.IsSuccessStatusCode
                ? await response.Content.ReadAsByteArrayAsync()
                : null;
        }

        public async Task<int> MarkDayAsPreparingAsync(DateTime date)
        {
            var response = await _httpClient.PostAsync($"api/orders/mark-day-preparing?date={date:yyyy-MM-dd}", null);
            if (!response.IsSuccessStatusCode)
                return 0;

            return await response.Content.ReadFromJsonAsync<int>();
        }

        public async Task<byte[]?> ExportAccountingCsvAsync(DateTime fromDate, DateTime toDate)
        {
            var response = await _httpClient.GetAsync($"api/orders/accounting-export?from={fromDate:yyyy-MM-dd}&to={toDate:yyyy-MM-dd}");
            return response.IsSuccessStatusCode
                ? await response.Content.ReadAsByteArrayAsync()
                : null;
        }

    }
}
