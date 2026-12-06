using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.PickupPoints
{
    public class CreateTimeSlotDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Pickup point is required.")]
        public int PickupPointId { get; set; }

        [Required(ErrorMessage = "Time range is required (e.g. 08:30 - 10:00).")]
        [MaxLength(50)]
        public string TimeRange { get; set; } = string.Empty;

        [Range(1, 500, ErrorMessage = "Capacity must be between 1 and 500.")]
        public int MaxOrders { get; set; } = 15;

        public bool IsActive { get; set; } = true;
    }
}
