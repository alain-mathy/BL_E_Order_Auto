using BL_E_Order_Auto.Shared.DTOs.PickupPoints;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientPickupPointService : IPickupPointService
    {
        private readonly HttpClient _httpClient;

        public ClientPickupPointService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<PickupPointDto>> GetAllAsync(bool onlyActive = false)
        {
            return await _httpClient.GetFromJsonAsync<IEnumerable<PickupPointDto>>($"api/pickuppoints?onlyActive={onlyActive}")
                   ?? Enumerable.Empty<PickupPointDto>();
        }

        public async Task<PickupPointDto?> GetByIdAsync(int id)
        {
            var response = await _httpClient.GetAsync($"api/pickuppoints/{id}");
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<PickupPointDto>();
        }

        public async Task<PickupPointDto?> CreateAsync(CreatePickupPointDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/pickuppoints", dto);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<PickupPointDto>();
        }

        public async Task<bool> UpdateAsync(int id, UpdatePickupPointDto dto)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/pickuppoints/{id}", dto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/pickuppoints/{id}");
            return response.IsSuccessStatusCode;
        }

        public async Task<TimeSlotDto?> AddTimeSlotAsync(CreateTimeSlotDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/pickuppoints/timeslots", dto);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<TimeSlotDto>();
        }

        public async Task<bool> DeleteTimeSlotAsync(int timeSlotId)
        {
            var response = await _httpClient.DeleteAsync($"api/pickuppoints/timeslots/{timeSlotId}");
            return response.IsSuccessStatusCode;
        }

        public async Task<IEnumerable<TimeSlotAvailabilityDto>> GetSlotAvailabilityAsync(int pickupPointId, DateTime date)
        {
            string formattedDate = date.ToString("yyyy-MM-dd");
            return await _httpClient.GetFromJsonAsync<IEnumerable<TimeSlotAvailabilityDto>>(
                       $"api/pickuppoints/{pickupPointId}/availability?date={formattedDate}")
                   ?? Enumerable.Empty<TimeSlotAvailabilityDto>();
        }
    }
}
