using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.PromoCode
{
    public class PromoCodeValidationResultDto
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public decimal DiscountAmount { get; set; }
    }
}
