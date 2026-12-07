using BL_E_Order_Auto.Shared.DTOs.Orders;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Dashboard
{
    public class AdminDashboardDto
    {
        // Key Performance Indicators (KPIs)
        public decimal TotalRevenueInclVat { get; set; }
        public decimal TodayRevenueInclVat { get; set; }
        public int TotalOrdersCount { get; set; }
        public int TodayPickupsCount { get; set; }
        public int PendingPreparationCount { get; set; }
        public int ActiveCustomersCount { get; set; }

        // Lists & Alerts
        public List<LowStockProductDto> LowStockProducts { get; set; } = new();
        public List<TopSellingProductDto> TopSellingProducts { get; set; } = new();
        public List<OrderDto> TodayPickupOrders { get; set; } = new();
    }
}
