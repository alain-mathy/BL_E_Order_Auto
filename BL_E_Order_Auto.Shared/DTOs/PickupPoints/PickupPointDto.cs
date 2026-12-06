using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.PickupPoints
{
    public class PickupPointDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string StreetAddress { get; set; } = string.Empty;
        public string PostalCode { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string? OpeningHours { get; set; }
        public bool IsActive { get; set; }

        public string DisplayLabel => $"{Name} ({StreetAddress}, {PostalCode} {City})";
        public List<TimeSlotDto> TimeSlots { get; set; } = new();

    }
}
