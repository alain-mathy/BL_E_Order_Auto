namespace BL_E_Order_Auto.Entities
{
    public class PromoCode
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty; // e.g., "WELCOME10"
        public string? Description { get; set; }
        public decimal DiscountPercentage { get; set; } // e.g., 10 for 10% off (0 if fixed amount)
        public decimal FixedDiscountAmount { get; set; } // e.g., 5.00 for 5€ off (0 if percentage)
        public decimal MinimumOrderAmount { get; set; } // e.g., 30.00€ minimum cart
        public DateTime ValidFrom { get; set; } = DateTime.UtcNow;
        public DateTime ValidUntil { get; set; } = DateTime.UtcNow.AddMonths(1);
        public int? MaxUses { get; set; }
        public int CurrentUses { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }
}
