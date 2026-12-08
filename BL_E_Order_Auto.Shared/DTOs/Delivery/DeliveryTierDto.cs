using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Delivery
{
    public class DeliveryTierDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal MinOrderAmount { get; set; }
        public decimal? MaxOrderAmount { get; set; }
        public decimal DeliveryFee { get; set; }
        public bool IsActive { get; set; }
    }
}
