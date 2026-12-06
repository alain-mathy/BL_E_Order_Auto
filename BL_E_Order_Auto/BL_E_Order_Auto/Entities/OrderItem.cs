namespace BL_E_Order_Auto.Entities
{
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }

        // Product snapshot at purchase time
        public string ProductName { get; set; } = string.Empty;
        public bool IsPack { get; set; }
        public string FormatLabel { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPriceInclVat { get; set; }
        public decimal VatRate { get; set; }
        public decimal LineTotalInclVat { get; set; }

        // Navigation properties
        public Order Order { get; set; } = null!;
        public Product Product { get; set; } = null!;
    }
}
