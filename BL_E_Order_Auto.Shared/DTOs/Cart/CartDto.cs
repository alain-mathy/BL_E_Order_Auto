using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Cart
{
    public class CartDto
    {
        public int Id { get; set; }
        public List<CartItemDto> Items { get; set; } = new();
        public int TotalItemsCount => Items.Sum(i => i.Quantity);
        public decimal SubTotalExclVat => Items.Sum(i => i.LineTotalExclVat);
        public decimal TotalVat => Items.Sum(i => i.LineVatAmount);
        public decimal GrandTotalInclVat => Items.Sum(i => i.LineTotalInclVat);
    }
}
