using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Orders
{
    public class ReorderResultDto
    {
        public bool Success { get; set; }
        public int AddedItemsCount { get; set; }
        public List<string> UnavailableProducts { get; set; } = new();
    }
}
