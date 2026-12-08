using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Orders
{
    public class CreateOrderDto
    {
        [Required(ErrorMessage = "Please select a collection point.")]
        [MaxLength(150)]
        public string PickupStoreName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Pickup date is required.")]
        public DateTime PickupDate { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Please select a pickup time slot.")]
        [MaxLength(50)]
        public string PickupTimeRange { get; set; } = string.Empty;

        [MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
        public string? CustomerNotes { get; set; }
        public string? PromoCode { get; set; }
        public bool IsHomeDelivery { get; set; }
        public string? DeliveryAddress { get; set; }

    }
}
