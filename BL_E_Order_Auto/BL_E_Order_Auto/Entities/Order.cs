using BL_E_Order_Auto.Shared.Enums;

namespace BL_E_Order_Auto.Entities
{
    public class Order
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public int UserId { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        // Collection / Pickup details (compatible with PickupPoint & TimeSlot later)
        public string PickupStoreName { get; set; } = string.Empty;
        public DateTime PickupDate { get; set; }
        public string PickupTimeRange { get; set; } = string.Empty;
        public string? CustomerNotes { get; set; }

        // Financial snapshot (EUR)
        public decimal SubTotalExclVat { get; set; }
        public decimal TotalVat { get; set; }
        public decimal GrandTotalInclVat { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsPaid { get; set; }
        public string? StripeSessionId { get; set; }

        public string? AppliedPromoCode { get; set; }
        public decimal DiscountAmount { get; set; }

        public bool IsHomeDelivery { get; set; } = false;
        public decimal DeliveryFee { get; set; } = 0m;
        public string? DeliveryAddress { get; set; }


        // Navigation properties
        public User User { get; set; } = null!;
        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}
