namespace BL_E_Order_Auto.Entities
{
    public class DeliveryTier
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty; // e.g., "Standard Delivery (< 25€)"
        public decimal MinOrderAmount { get; set; } // e.g., 0.00
        public decimal? MaxOrderAmount { get; set; } // e.g., 24.99 (null = no upper limit, e.g., >= 50.00)
        public decimal DeliveryFee { get; set; } // e.g., 6.95 (0.00 for Free Delivery >= 50€)
        public bool IsActive { get; set; } = true;
    }
}
