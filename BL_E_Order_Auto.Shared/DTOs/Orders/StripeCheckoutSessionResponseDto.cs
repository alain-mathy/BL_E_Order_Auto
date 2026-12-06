using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Orders
{
    public class StripeCheckoutSessionResponseDto
    {
        public string CheckoutUrl { get; set; } = string.Empty;
        public int OrderId { get; set; }
    }

}
