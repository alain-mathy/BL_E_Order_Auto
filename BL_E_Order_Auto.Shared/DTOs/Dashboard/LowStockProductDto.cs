using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Dashboard
{
    public class LowStockProductDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int UnitStock { get; set; }
        public int? PackStock { get; set; }
        public bool HasPackOption { get; set; }
    }
}
