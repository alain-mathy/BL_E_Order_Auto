namespace BL_E_Order_Auto.Entities
{
    public class Promotion
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty; // e.g., "-20% Weekend Deal", "Promo"
        public decimal DiscountPercentage { get; set; } // e.g., 20.00m for 20%
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; } = true;

        // Foreign key & navigation property
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
    }

}
