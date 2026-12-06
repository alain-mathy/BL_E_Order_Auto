using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.Orders;
using BL_E_Order_Auto.Shared.Enums;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using Stripe;
using System.Security.Claims;

namespace BL_E_Order_Auto.Services
{
    public class ServerOrderService : IOrderService
    {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;

        public ServerOrderService(AppDbContext context, IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
        }

        private string _stripeApiKey => _configuration["StripeSettings:SecretKey"];

        private (int? UserId, bool IsAdmin) GetCurrentUser()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return (null, false);

            var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int? userId = int.TryParse(idClaim, out int parsedId) ? parsedId : null;
            bool isAdmin = user.IsInRole("Admin");

            return (userId, isAdmin);
        }

        public async Task<OrderDto?> PlaceOrderAsync(CreateOrderDto dto)
        {
            var (userId, isAdmin) = GetCurrentUser();
            if (!userId.HasValue || isAdmin)
                return null;

            if (dto.PickupDate.Date < DateTime.UtcNow.Date)
                return null;

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var cart = await _context.Carts
                    .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                            .ThenInclude(p => p.Promotions)
                    .FirstOrDefaultAsync(c => c.UserId == userId.Value);

                if (cart == null || !cart.Items.Any())
                    return null;

                var now = DateTime.UtcNow;
                var orderItems = new List<OrderItem>();
                decimal totalInclVat = 0m;
                decimal totalExclVat = 0m;

                // Verify time slot capacity before deducting stock
                var store = await _context.PickupPoints
                    .AsNoTracking()
                    .Include(pp => pp.TimeSlots)
                    .FirstOrDefaultAsync(pp =>
                        (pp.Name + " (" + pp.StreetAddress + ", " + pp.PostalCode + " " + pp.City + ")") == dto.PickupStoreName.Trim()
                        && pp.IsActive);

                if (store != null)
                {
                    var slot = store.TimeSlots.FirstOrDefault(ts => ts.TimeRange == dto.PickupTimeRange.Trim() && ts.IsActive);
                    if (slot == null)
                        return null;

                    int existingBookings = await _context.Orders
                        .CountAsync(o => o.PickupStoreName == dto.PickupStoreName.Trim()
                                         && o.PickupDate == dto.PickupDate.Date
                                         && o.PickupTimeRange == dto.PickupTimeRange.Trim()
                                         && o.Status != OrderStatus.Cancelled);

                    if (existingBookings >= slot.MaxOrders)
                        return null;
                }


                foreach (var cartItem in cart.Items)
                {
                    var product = cartItem.Product;
                    if (product == null || !product.IsAvailable)
                        return null;

                    // Verify and deduct stock atomically
                    if (cartItem.IsPack)
                    {
                        int availablePacks = product.PackStockQuantity ?? 0;
                        if (!product.HasPackOption || availablePacks < cartItem.Quantity)
                            return null;

                        product.PackStockQuantity = availablePacks - cartItem.Quantity;
                    }
                    else
                    {
                        if (!product.IsSoldByUnit || product.StockQuantity < cartItem.Quantity)
                            return null;

                        product.StockQuantity -= cartItem.Quantity;
                    }

                    // Compute effective price with active promotion snapshot
                    var activePromo = product.Promotions
                        .Where(pr => pr.IsActive && pr.StartDate <= now && pr.EndDate >= now)
                        .OrderByDescending(pr => pr.DiscountPercentage)
                        .FirstOrDefault();

                    decimal basePrice = cartItem.IsPack ? (product.PackPrice ?? 0m) : product.UnitPrice;
                    decimal effectiveUnitPrice = activePromo != null
                        ? Math.Round(basePrice * (1 - activePromo.DiscountPercentage / 100m), 2)
                        : basePrice;

                    decimal lineTotalInclVat = Math.Round(effectiveUnitPrice * cartItem.Quantity, 2);
                    decimal lineTotalExclVat = Math.Round(lineTotalInclVat / (1 + product.VatRate / 100m), 2);

                    totalInclVat += lineTotalInclVat;
                    totalExclVat += lineTotalExclVat;

                    string formatLabel = cartItem.IsPack
                        ? (product.PackLabel ?? $"Pack of {product.PackQuantity}")
                        : product.UnitLabel;

                    orderItems.Add(new OrderItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        IsPack = cartItem.IsPack,
                        FormatLabel = formatLabel,
                        Quantity = cartItem.Quantity,
                        UnitPriceInclVat = effectiveUnitPrice,
                        VatRate = product.VatRate,
                        LineTotalInclVat = lineTotalInclVat
                    });
                }

                string orderNumber = $"CG-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

                var order = new Order
                {
                    OrderNumber = orderNumber,
                    UserId = userId.Value,
                    Status = OrderStatus.Pending,
                    PickupStoreName = dto.PickupStoreName.Trim(),
                    PickupDate = dto.PickupDate.Date,
                    PickupTimeRange = dto.PickupTimeRange.Trim(),
                    CustomerNotes = dto.CustomerNotes?.Trim(),
                    SubTotalExclVat = totalExclVat,
                    TotalVat = totalInclVat - totalExclVat,
                    GrandTotalInclVat = totalInclVat,
                    Items = orderItems
                };

                _context.Orders.Add(order);

                // Clear customer's cart upon successful order creation
                _context.CartItems.RemoveRange(cart.Items);
                cart.UpdatedAt = now;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetOrderByIdAsync(order.Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IEnumerable<OrderDto>> GetMyOrdersAsync()
        {
            var (userId, _) = GetCurrentUser();
            if (!userId.HasValue)
                return Enumerable.Empty<OrderDto>();

            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.Items)
                .Where(o => o.UserId == userId.Value)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return orders.Select(MapToDto);
        }

        public async Task<IEnumerable<OrderDto>> GetAllOrdersAsync()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.Items)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return orders.Select(MapToDto);
        }

        public async Task<OrderDto?> GetOrderByIdAsync(int id)
        {
            var (userId, isAdmin) = GetCurrentUser();
            if (!userId.HasValue)
                return null;

            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return null;

            if (!isAdmin && order.UserId != userId.Value)
                return null;

            return MapToDto(order);
        }

        public async Task<bool> UpdateOrderStatusAsync(int id, OrderStatus newStatus)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null || order.Status == newStatus)
                return false;

            // Restock items if the order is being cancelled from an active status
            if (newStatus == OrderStatus.Cancelled && order.Status != OrderStatus.Cancelled)
            {
                foreach (var item in order.Items)
                {
                    if (item.Product == null) continue;

                    if (item.IsPack)
                    {
                        item.Product.PackStockQuantity = (item.Product.PackStockQuantity ?? 0) + item.Quantity;
                    }
                    else
                    {
                        item.Product.StockQuantity += item.Quantity;
                    }
                }
            }

            order.Status = newStatus;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<StripeCheckoutSessionResponseDto?> CreateStripeCheckoutSessionAsync(CreateOrderDto dto)
        {
            var client = new StripeClient(_stripeApiKey);
            var service = new Stripe.Checkout.SessionService(client);

            // 1. Create the order atomically (deducts stock and clears cart) with IsPaid = false
            var order = await PlaceOrderAsync(dto);
            if (order == null)
                return null;

            var request = _httpContextAccessor.HttpContext?.Request;
            string baseUrl = $"{request?.Scheme}://{request?.Host}";

            // 2. Build Stripe line items from the newly created order
            var lineItems = order.Items.Select(item => new Stripe.Checkout.SessionLineItemOptions
            {
                Quantity = item.Quantity,
                PriceData = new Stripe.Checkout.SessionLineItemPriceDataOptions
                {
                    Currency = "eur",
                    UnitAmount = (long)Math.Round(item.UnitPriceInclVat * 100m), // Stripe expects cents
                    ProductData = new Stripe.Checkout.SessionLineItemPriceDataProductDataOptions
                    {
                        Name = $"{item.ProductName} ({item.FormatLabel})"
                    }
                }
            }).ToList();

            var options = new Stripe.Checkout.SessionCreateOptions
            {
                Mode = "payment",
                CustomerEmail = order.CustomerEmail,
                LineItems = lineItems,
                SuccessUrl = $"{baseUrl}/checkout/success?session_id={{CHECKOUT_SESSION_ID}}",
                CancelUrl = $"{baseUrl}/checkout/cancel?orderId={order.Id}",
                Metadata = new Dictionary<string, string>
                {
                    { "OrderId", order.Id.ToString() },
                    { "OrderNumber", order.OrderNumber }
                }
            };

            var session = await service.CreateAsync(options);

            // 3. Save Stripe Session ID on the Order
            var orderEntity = await _context.Orders.FindAsync(order.Id);
            if (orderEntity != null)
            {
                orderEntity.StripeSessionId = session.Id;
                await _context.SaveChangesAsync();
            }

            return new StripeCheckoutSessionResponseDto
            {
                CheckoutUrl = session.Url,
                OrderId = order.Id
            };
        }

        public async Task<OrderDto?> ConfirmStripePaymentAsync(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                return null;

            var client = new StripeClient(_stripeApiKey);
            var service = new Stripe.Checkout.SessionService(client);
            var session = await service.GetAsync(sessionId);

            if (session == null || session.PaymentStatus != "paid")
                return null;

            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.StripeSessionId == sessionId);

            if (order == null)
                return null;

            if (!order.IsPaid || order.Status != OrderStatus.Completed)
            {
                order.IsPaid = true;
                order.Status = OrderStatus.Completed;
                await _context.SaveChangesAsync();
            }

            return MapToDto(order);
        }

        public async Task<bool> CancelUnpaidOrderAsync(int orderId)
        {
            var (userId, isAdmin) = GetCurrentUser();
            if (!userId.HasValue || isAdmin)
                return false;

            var order = await _context.Orders
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId.Value);

            if (order == null || order.IsPaid)
                return false;

            if (order.Status == OrderStatus.Cancelled)
                return true;

            // Restock reserved items back to inventory
            foreach (var item in order.Items)
            {
                if (item.Product == null)
                    continue;

                if (item.IsPack)
                {
                    item.Product.PackStockQuantity = (item.Product.PackStockQuantity ?? 0) + item.Quantity;
                }
                else
                {
                    item.Product.StockQuantity += item.Quantity;
                }
            }

            order.Status = OrderStatus.Cancelled;
            await _context.SaveChangesAsync();
            return true;
        }

        private static OrderDto MapToDto(Order order)
        {
            return new OrderDto
            {
                Id = order.Id,
                OrderNumber = order.OrderNumber,
                UserId = order.UserId,
                CustomerName = order.User != null ? $"{order.User.FirstName} {order.User.LastName}" : string.Empty,
                CustomerEmail = order.User?.Email ?? string.Empty,
                Status = order.Status,
                IsPaid = order.IsPaid,
                PickupStoreName = order.PickupStoreName,
                PickupDate = order.PickupDate,
                PickupTimeRange = order.PickupTimeRange,
                CustomerNotes = order.CustomerNotes,
                SubTotalExclVat = order.SubTotalExclVat,
                TotalVat = order.TotalVat,
                GrandTotalInclVat = order.GrandTotalInclVat,
                CreatedAt = order.CreatedAt,
                Items = order.Items.Select(i => new OrderItemDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    IsPack = i.IsPack,
                    FormatLabel = i.FormatLabel,
                    Quantity = i.Quantity,
                    UnitPriceInclVat = i.UnitPriceInclVat,
                    VatRate = i.VatRate,
                    LineTotalInclVat = i.LineTotalInclVat
                }).ToList()
            };
        }

    }
}