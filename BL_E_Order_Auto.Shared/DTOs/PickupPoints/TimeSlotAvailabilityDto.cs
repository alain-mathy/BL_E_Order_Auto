using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.PickupPoints
{
    public class TimeSlotAvailabilityDto
    {
        public int TimeSlotId { get; set; }
        public string TimeRange { get; set; } = string.Empty;
        public int MaxOrders { get; set; }
        public int BookedOrders { get; set; }
        public int RemainingCapacity => Math.Max(0, MaxOrders - BookedOrders);
        public bool IsFull => RemainingCapacity <= 0;
    }
}