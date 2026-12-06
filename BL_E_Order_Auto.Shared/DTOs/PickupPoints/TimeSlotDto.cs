using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.PickupPoints
{
    public class TimeSlotDto
    {
        public int Id { get; set; }
        public int PickupPointId { get; set; }
        public string TimeRange { get; set; } = string.Empty;
        public int MaxOrders { get; set; }
        public bool IsActive { get; set; }
    }
}
