using BL_E_Order_Auto.Shared.DTOs.Delivery;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IDeliveryService
    {
        Task<IEnumerable<DeliveryTierDto>> GetAllTiersAsync();
        Task<DeliveryTierDto?> CreateTierAsync(CreateDeliveryTierDto dto);
        Task<bool> ToggleTierActiveAsync(int id);
        Task<bool> DeleteTierAsync(int id);
        Task<DeliveryQuoteDto> CalculateDeliveryFeeAsync(decimal orderAmountInclVat);
    }
}
