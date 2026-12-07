using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Shared.DTOs.Dashboard;
using BL_E_Order_Auto.Shared.DTOs.Orders;
using BL_E_Order_Auto.Shared.Enums;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BL_E_Order_Auto.Services
{
    public class ServerDashboardService : IDashboardService
    {
        private readonly AppDbContext _context;

        public ServerDashboardService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<AdminDashboardDto> GetAdminDashboardAsync()
        {
            var today = DateTime.UtcNow.Date;

            // 1. Orders statistics (excluding cancelled orders for revenue)
            var nonCancelledOrders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.Items)
                .Where(o => o.Status != OrderStatus.Cancelled)
                .ToListAsync();

            var paidOrders = nonCancelledOrders.Where(o => o.IsPaid).ToList();

            decimal totalRevenue = paidOrders.Sum(o => o.GrandTotalInclVat);
            decimal todayRevenue = paidOrders
                .Where(o => o.CreatedAt.Date == today)
                .Sum(o => o.GrandTotalInclVat);

            int pendingPreparation = nonCancelledOrders.Count(o =>
                o.Status == OrderStatus.Pending || o.Status == OrderStatus.Preparing);

            var todayPickupOrders = nonCancelledOrders
                .Where(o => o.PickupDate.Date == today)
                .OrderBy(o => o.PickupTimeRange)
                .Select(o => new OrderDto
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    CustomerName = o.User != null ? $"{o.User.FirstName} {o.User.LastName}" : string.Empty,
                    CustomerEmail = o.User?.Email ?? string.Empty,
                    Status = o.Status,
                    IsPaid = o.IsPaid,
                    PickupStoreName = o.PickupStoreName,
                    PickupDate = o.PickupDate,
                    PickupTimeRange = o.PickupTimeRange,
                    GrandTotalInclVat = o.GrandTotalInclVat
                })
                .ToList();

            // 2. Active customers count
            int activeCustomers = await _context.Users
                .AsNoTracking()
                .CountAsync(u => !u.IsDeleted && u.Role.Name == "Customer");

            // 3. Low stock products alert (threshold <= 10 units or <= 5 packs)
            var lowStockProducts = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.IsAvailable && (
                    (p.IsSoldByUnit && p.StockQuantity <= 10) ||
                    (p.HasPackOption && (p.PackStockQuantity ?? 0) <= 5)
                ))
                .OrderBy(p => p.StockQuantity)
                .Take(10)
                .Select(p => new LowStockProductDto
                {
                    ProductId = p.Id,
                    ProductName = p.Name,
                    CategoryName = p.Category != null ? p.Category.Name : string.Empty,
                    UnitStock = p.StockQuantity,
                    PackStock = p.PackStockQuantity,
                    HasPackOption = p.HasPackOption
                })
                .ToListAsync();

            // 4. Top 5 selling products
            var topSelling = nonCancelledOrders
                .SelectMany(o => o.Items)
                .GroupBy(i => new { i.ProductId, i.ProductName })
                .Select(g => new TopSellingProductDto
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.ProductName,
                    TotalQuantitySold = g.Sum(x => x.Quantity),
                    TotalRevenueInclVat = g.Sum(x => x.LineTotalInclVat)
                })
                .OrderByDescending(x => x.TotalQuantitySold)
                .Take(5)
                .ToList();

            return new AdminDashboardDto
            {
                TotalRevenueInclVat = totalRevenue,
                TodayRevenueInclVat = todayRevenue,
                TotalOrdersCount = nonCancelledOrders.Count,
                TodayPickupsCount = todayPickupOrders.Count,
                PendingPreparationCount = pendingPreparation,
                ActiveCustomersCount = activeCustomers,
                LowStockProducts = lowStockProducts,
                TopSellingProducts = topSelling,
                TodayPickupOrders = todayPickupOrders
            };
        }
    }
}
