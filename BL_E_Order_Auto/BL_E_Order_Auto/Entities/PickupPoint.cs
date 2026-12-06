namespace BL_E_Order_Auto.Entities
{
    public class PickupPoint
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty; // e.g., "Collect & Go Namur"
        public string StreetAddress { get; set; } = string.Empty; // e.g., "Chaussée de Louvain 45"
        public string PostalCode { get; set; } = string.Empty; // e.g., "5000"
        public string City { get; set; } = string.Empty; // e.g., "Namur"
        public string? OpeningHours { get; set; } // e.g., "Mon-Sat: 08:30 - 20:00"
        public bool IsActive { get; set; } = true;
        public ICollection<TimeSlot> TimeSlots { get; set; } = new List<TimeSlot>();

    }
}
