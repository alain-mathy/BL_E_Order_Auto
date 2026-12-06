namespace BL_E_Order_Auto.Entities
{
    public class TimeSlot
    {
        public int Id { get; set; }
        public int PickupPointId { get; set; }
        public string TimeRange { get; set; } = string.Empty; // e.g., "08:30 - 10:00"
        public int MaxOrders { get; set; } = 15; // Optional capacity per slot
        public bool IsActive { get; set; } = true;

        // Navigation property
        public PickupPoint PickupPoint { get; set; } = null!;
    }
}
