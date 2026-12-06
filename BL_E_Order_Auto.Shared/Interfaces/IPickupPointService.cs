using BL_E_Order_Auto.Shared.DTOs.PickupPoints;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IPickupPointService
    {
        Task<IEnumerable<PickupPointDto>> GetAllAsync(bool onlyActive = false);
        Task<PickupPointDto?> GetByIdAsync(int id);
        Task<PickupPointDto?> CreateAsync(CreatePickupPointDto dto);
        Task<bool> UpdateAsync(int id, UpdatePickupPointDto dto);
        Task<bool> DeleteAsync(int id);
        Task<TimeSlotDto?> AddTimeSlotAsync(CreateTimeSlotDto dto);
        Task<bool> DeleteTimeSlotAsync(int timeSlotId);
        Task<IEnumerable<TimeSlotAvailabilityDto>> GetSlotAvailabilityAsync(int pickupPointId, DateTime date);


    }
}
