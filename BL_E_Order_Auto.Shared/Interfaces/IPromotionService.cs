using BL_E_Order_Auto.Shared.DTOs.Promotion;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IPromotionService
    {
        Task<IEnumerable<PromotionDto>> GetAllAsync(bool onlyCurrentlyValid = false);
        Task<PromotionDto?> GetByIdAsync(int id);
        Task<PromotionDto?> CreateAsync(CreatePromotionDto dto);
        Task<bool> UpdateAsync(int id, UpdatePromotionDto dto);
        Task<bool> DeleteAsync(int id);
    }
}
