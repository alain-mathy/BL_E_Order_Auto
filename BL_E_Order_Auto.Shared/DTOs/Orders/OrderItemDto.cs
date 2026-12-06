using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Orders
{
    public class OrderItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public bool IsPack { get; set; }
        public string FormatLabel { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPriceInclVat { get; set; }
        public decimal VatRate { get; set; }
        public decimal LineTotalInclVat { get; set; }
    }
}
