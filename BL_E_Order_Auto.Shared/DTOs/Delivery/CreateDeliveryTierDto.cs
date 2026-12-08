using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Delivery
{
    public class CreateDeliveryTierDto
    {
        [Required(ErrorMessage = "Tier name is required.")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0, 10000)]
        public decimal MinOrderAmount { get; set; }

        [Range(0, 10000)]
        public decimal? MaxOrderAmount { get; set; }

        [Range(0, 500)]
        public decimal DeliveryFee { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
