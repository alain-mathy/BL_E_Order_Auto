using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Cart
{
    public class CartItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsPack { get; set; }
        public string FormatLabel { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public int AvailableStock { get; set; }
        public decimal VatRate { get; set; }

        // Effective unit/pack price (including any active promotion)
        public decimal OriginalPrice { get; set; }
        public decimal EffectivePrice { get; set; }
        public bool HasPromotion => EffectivePrice < OriginalPrice;

        // Line totals
        public decimal LineTotalInclVat => Math.Round(EffectivePrice * Quantity, 2);
        public decimal LineTotalExclVat => Math.Round(LineTotalInclVat / (1 + VatRate / 100m), 2);
        public decimal LineVatAmount => LineTotalInclVat - LineTotalExclVat;
    }
}
