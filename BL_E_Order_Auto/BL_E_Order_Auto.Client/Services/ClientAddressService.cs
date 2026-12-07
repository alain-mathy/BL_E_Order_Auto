using BL_E_Order_Auto.Shared.DTOs.Address;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;
using System.Text.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientAddressService : IAddressService
    {
        private readonly HttpClient _http;

        // Configure case-insensitive options to force camelCase JSON to map onto PascalCase C# DTOs
        private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };
        public ClientAddressService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<ProxyAddressItem>> SearchAddressesAsync(string query, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length < 3)
                return new List<ProxyAddressItem>();

            return await _http.GetFromJsonAsync<List<ProxyAddressItem>>($"api/addresses/address-proxy?query={Uri.EscapeDataString(query)}", _jsonOptions, token)
                   ?? new List<ProxyAddressItem>();
        }
    }
}
