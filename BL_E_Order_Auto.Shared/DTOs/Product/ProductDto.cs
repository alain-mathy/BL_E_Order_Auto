using BL_E_Order_Auto.Shared.DTOs.Promotion;
using BL_E_Order_Auto.Shared.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Product
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }

        public NutriScore NutriScore { get; set; }
        public decimal VatRate { get; set; }

        // Unit purchasing option
        public bool IsSoldByUnit { get; set; }
        public decimal UnitPrice { get; set; }
        public string UnitLabel { get; set; } = string.Empty;

        // Pack purchasing option
        public bool HasPackOption { get; set; }
        public int? PackQuantity { get; set; }
        public decimal? PackPrice { get; set; }
        public string? PackLabel { get; set; }
        public int? PackStockQuantity { get; set; }

        public int StockQuantity { get; set; }
        public bool IsAvailable { get; set; }

        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;

        // Active promotion info (null if no active promotion)
        public PromotionDto? ActivePromotion { get; set; }

        // Computed discounted prices
        public decimal EffectiveUnitPrice => ActivePromotion != null
            ? Math.Round(UnitPrice * (1 - ActivePromotion.DiscountPercentage / 100m), 2)
            : UnitPrice;

        public decimal? EffectivePackPrice => PackPrice.HasValue && ActivePromotion != null
            ? Math.Round(PackPrice.Value * (1 - ActivePromotion.DiscountPercentage / 100m), 2)
            : PackPrice;
    }
}
