using BL_E_Order_Auto.Shared.DTOs.Dashboard;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientDashboardService : IDashboardService
    {
        private readonly HttpClient _httpClient;

        public ClientDashboardService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<AdminDashboardDto> GetAdminDashboardAsync()
        {
            return await _httpClient.GetFromJsonAsync<AdminDashboardDto>("api/dashboard/admin")
                   ?? new AdminDashboardDto();
        }
    }
}
