using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.PromoCode
{
    public class CreatePromoCodeDto
    {
        [Required(ErrorMessage = "Promo code is required.")]
        [MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Description { get; set; }

        [Range(0, 100)]
        public decimal DiscountPercentage { get; set; }

        [Range(0, 10000)]
        public decimal FixedDiscountAmount { get; set; }

        [Range(0, 10000)]
        public decimal MinimumOrderAmount { get; set; }

        public DateTime ValidFrom { get; set; } = DateTime.Today;
        public DateTime ValidUntil { get; set; } = DateTime.Today.AddMonths(1);
        public int? MaxUses { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
