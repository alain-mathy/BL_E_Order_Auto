
using BL_E_Order_Auto.Shared.Enums;

namespace BL_E_Order_Auto.Entities
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }

        // Nutrition & Tax (Belgian VAT: typically 6% for food, 21% for alcohol/non-food)
        public NutriScore NutriScore { get; set; } = NutriScore.None;
        public decimal VatRate { get; set; } = 6.00m;

        // Unit purchasing option
        public bool IsSoldByUnit { get; set; } = true;
        public decimal UnitPrice { get; set; }
        public string UnitLabel { get; set; } = "piece";

        // Pack / Bulk purchasing option (e.g., 1 pack = 6, 15, or 30 units)
        public bool HasPackOption { get; set; }
        public int? PackQuantity { get; set; }
        public decimal? PackPrice { get; set; }
        public string? PackLabel { get; set; }
        public int? PackStockQuantity { get; set; }

        // Stock (tracked in base units) & availability
        public int StockQuantity { get; set; }
        public bool IsAvailable { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Foreign key & navigation properties
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;
        public ICollection<Promotion> Promotions { get; set; } = new List<Promotion>();
    }
}
