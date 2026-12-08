using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Delivery
{
    public class DeliveryQuoteDto
    {
        public decimal DeliveryFee { get; set; }
        public bool IsFreeDelivery => DeliveryFee <= 0m;
        public string TierName { get; set; } = string.Empty;
        public decimal AmountRemainingForFreeDelivery { get; set; }
    }
}
