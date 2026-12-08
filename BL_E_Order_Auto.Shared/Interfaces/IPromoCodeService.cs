using BL_E_Order_Auto.Shared.DTOs.PromoCode;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IPromoCodeService
    {
        Task<IEnumerable<PromoCodeDto>> GetAllAsync();
        Task<PromoCodeDto?> CreateAsync(CreatePromoCodeDto dto);
        Task<bool> ToggleActiveAsync(int id);
        Task<bool> DeleteAsync(int id);
        Task<PromoCodeValidationResultDto> ValidateCodeAsync(string code, decimal cartTotalInclVat);
    }
}
