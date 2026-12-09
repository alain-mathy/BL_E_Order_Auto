using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.Orders;
using BL_E_Order_Auto.Shared.Enums;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using Stripe;
using System.IO.Compression;
using System.Security.Claims;

namespace BL_E_Order_Auto.Services
{
    public class ServerOrderService : IOrderService
    {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;
        private readonly IDeliveryService _deliveryService;

        public ServerOrderService(AppDbContext context, IHttpContextAccessor httpContextAccessor, IConfiguration configuration, IEmailService emailService, IDeliveryService deliveryService)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _emailService = emailService;
            _deliveryService = deliveryService;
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

            if (dto.PickupDate.Date <= DateTime.UtcNow.Date)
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

                // Verify time slot capacity before deducting stock (only for Store Pickup)
                if (!dto.IsHomeDelivery)
                {
                    if (string.IsNullOrWhiteSpace(dto.PickupStoreName) || string.IsNullOrWhiteSpace(dto.PickupTimeRange))
                        return null;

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

                decimal deliveryFee = 0m;
                if (dto.IsHomeDelivery)
                {
                    if (string.IsNullOrWhiteSpace(dto.DeliveryAddress))
                        return null;

                    var deliveryQuote = await _deliveryService.CalculateDeliveryFeeAsync(totalInclVat);
                    deliveryFee = deliveryQuote.DeliveryFee;
                }

                // Validate and apply Promo Code if provided
                decimal discountAmount = 0m;
                string? appliedPromoCode = null;

                if (!string.IsNullOrWhiteSpace(dto.PromoCode))
                {
                    string normalizedCode = dto.PromoCode.Trim().ToUpperInvariant();
                    var promo = await _context.PromoCodes
                        .FirstOrDefaultAsync(pc => pc.Code == normalizedCode && pc.IsActive);

                    if (promo == null
                        || now < promo.ValidFrom
                        || now > promo.ValidUntil
                        || (promo.MaxUses.HasValue && promo.CurrentUses >= promo.MaxUses.Value)
                        || totalInclVat < promo.MinimumOrderAmount)
                    {
                        // Reject order if the submitted promo code is expired, used up, or invalid
                        return null;
                    }

                    discountAmount = promo.DiscountPercentage > 0
                        ? Math.Round(totalInclVat * (promo.DiscountPercentage / 100m), 2, MidpointRounding.AwayFromZero)
                        : promo.FixedDiscountAmount;

                    discountAmount = Math.Min(discountAmount, totalInclVat);
                    appliedPromoCode = promo.Code;
                    promo.CurrentUses += 1;

                    // Automatically deactivate single-use codes once redeemed
                    if (promo.MaxUses.HasValue && promo.CurrentUses >= promo.MaxUses.Value)
                    {
                        promo.IsActive = false;
                    }
                }

                decimal finalTotalInclVat = Math.Max(0m, totalInclVat - discountAmount) + deliveryFee;
                string orderNumber = $"CG-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

                var order = new Order
                {
                    OrderNumber = orderNumber,
                    UserId = userId.Value,
                    Status = OrderStatus.Pending,
                    PickupStoreName = dto.IsHomeDelivery ? "Home Delivery" : dto.PickupStoreName.Trim(),
                    PickupDate = dto.PickupDate.Date,
                    PickupTimeRange = dto.IsHomeDelivery ? "Home Delivery (09:00 - 18:00)" : dto.PickupTimeRange.Trim(),
                    IsHomeDelivery = dto.IsHomeDelivery,
                    DeliveryFee = deliveryFee,
                    DeliveryAddress = dto.IsHomeDelivery ? dto.DeliveryAddress?.Trim() : null,
                    CustomerNotes = dto.CustomerNotes?.Trim(),
                    SubTotalExclVat = totalExclVat,
                    TotalVat = totalInclVat - totalExclVat,
                    AppliedPromoCode = appliedPromoCode,
                    DiscountAmount = discountAmount,
                    GrandTotalInclVat = finalTotalInclVat,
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

        public async Task<bool> UpdateOrderStatusAsync(int orderId, OrderStatus newStatus)
        {
            var (_, isAdmin) = GetCurrentUser();
            if (!isAdmin)
                return false;

            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return false;

            var previousStatus = order.Status;
            if (previousStatus == newStatus)
                return true;

            order.Status = newStatus;
            await _context.SaveChangesAsync();

            // Send automatic email notification when order is ReadyForPickup
            if (newStatus == OrderStatus.ReadyForPickup
                && order.User != null
                && !string.IsNullOrWhiteSpace(order.User.Email))
            {
                try
                {
                    string subject = order.IsHomeDelivery
                        ? $"Collect & Go - Your Order {order.OrderNumber} is Out for Delivery!"
                        : $"Collect & Go - Your Order {order.OrderNumber} is Ready for Pickup!";

                    string locationTitle = order.IsHomeDelivery ? "Delivery Address" : "Collection Point";
                    string locationValue = order.IsHomeDelivery
                        ? (order.DeliveryAddress ?? "-")
                        : order.PickupStoreName;

                    string mainMessage = order.IsHomeDelivery
                        ? $"Great news! Your order <strong>{order.OrderNumber}</strong> has been prepared and is on its way to your address."
                        : $"Great news! Your order <strong>{order.OrderNumber}</strong> has been packed by our store team and is now ready for pickup.";

                    string htmlBody = $@"
                <div style='font-family: Arial, sans-serif; color: #333; max-width: 580px; margin: 0 auto; border: 1px solid #e9ecef; border-radius: 8px; overflow: hidden;'>
                    <div style='background-color: #198754; color: #ffffff; padding: 22px; text-align: center;'>
                        <h2 style='margin: 0;'>{(order.IsHomeDelivery ? "Your Order is On Its Way!" : "Your Order is Ready for Pickup!")}</h2>
                    </div>
                    <div style='padding: 24px;'>
                        <p>Hello <strong>{order.User.FirstName}</strong>,</p>
                        <p>{mainMessage}</p>
                        <div style='background-color: #f8f9fa; border-left: 4px solid #198754; padding: 14px; margin: 18px 0;'>
                            <p style='margin: 0 0 6px;'><strong>Order Number:</strong> {order.OrderNumber}</p>
                            <p style='margin: 0 0 6px;'><strong>{locationTitle}:</strong> {locationValue}</p>
                            <p style='margin: 0;'><strong>Date &amp; Slot:</strong> {order.PickupDate:dddd, MMM dd, yyyy} ({order.PickupTimeRange})</p>
                        </div>
                        <p style='font-size: 13px; color: #6c757d;'>
                            Please bring your order number when collecting your groceries. Thank you for shopping with <strong>Collect &amp; Go</strong>!
                        </p>
                    </div>
                </div>";

                    await _emailService.SendEmailWithAttachmentAsync(
                        order.User.Email,
                        $"{order.User.FirstName} {order.User.LastName}",
                        subject,
                        htmlBody);
                }
                catch
                {
                    // Best-effort email: do not fail status update if SMTP temporarily fails
                }
            }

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

            if (order.IsHomeDelivery && order.DeliveryFee > 0)
            {
                lineItems.Add(new Stripe.Checkout.SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new Stripe.Checkout.SessionLineItemPriceDataOptions
                    {
                        Currency = "eur",
                        UnitAmount = (long)Math.Round(order.DeliveryFee * 100m),
                        ProductData = new Stripe.Checkout.SessionLineItemPriceDataProductDataOptions
                        {
                            Name = "Home Delivery Fee"
                        }
                    }
                });
            }

            var options = new Stripe.Checkout.SessionCreateOptions
            {
                LineItems = lineItems,
                Mode = "payment",
                CustomerEmail = order.CustomerEmail,
                SuccessUrl = $"{baseUrl}/checkout/success?session_id={{CHECKOUT_SESSION_ID}}",
                CancelUrl = $"{baseUrl}/checkout/cancel?orderId={order.Id}",
                Metadata = new Dictionary<string, string>
                {
                    { "OrderId", order.Id.ToString() },
                    { "OrderNumber", order.OrderNumber }
                }
            };

            if (order.DiscountAmount > 0 && !string.IsNullOrWhiteSpace(order.AppliedPromoCode))
            {
                var couponService = new Stripe.CouponService(client);
                var stripeCoupon = await couponService.CreateAsync(new Stripe.CouponCreateOptions
                {
                    AmountOff = (long)Math.Round(order.DiscountAmount * 100m, MidpointRounding.AwayFromZero),
                    Currency = "eur",
                    Duration = "once",
                    Name = $"Promo {order.AppliedPromoCode}"
                });

                options.Discounts = new List<Stripe.Checkout.SessionDiscountOptions>
                {
                    new() { Coupon = stripeCoupon.Id }
                };
            }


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

            if (!order.IsPaid)
            {
                order.IsPaid = true;
                order.Status = OrderStatus.Pending;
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

        public async Task<byte[]?> GenerateOrderPdfAsync(int orderId)
        {
            var order = await GetOrderByIdAsync(orderId);
            if (order == null)
                return null;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));


                    // Header
                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("COLLECT & GO").FontSize(20).SemiBold().FontColor(Colors.Blue.Darken2);
                            col.Item().Text("Order Receipt & Pickup Voucher").FontSize(11).FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(180).AlignRight().Column(col =>
                        {
                            col.Item().Text($"Order #{order.OrderNumber}").FontSize(12).SemiBold();
                            col.Item().Text($"Date: {order.CreatedAt.ToLocalTime():MMM dd, yyyy HH:mm}").FontSize(9).FontColor(Colors.Grey.Darken1);
                            col.Item().Text($"Payment: {(order.IsPaid ? "PAID" : "UNPAID")}")
                                .FontSize(9).SemiBold()
                                .FontColor(order.IsPaid ? Colors.Green.Darken2 : Colors.Red.Darken2);
                        });
                        

                    });

                    // Content
                    page.Content().PaddingVertical(20).Column(col =>
                    {
                        // Customer & Pickup Info Box
                        col.Item().Background(Colors.Grey.Lighten4).Padding(12).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("CUSTOMER DETAILS").FontSize(9).SemiBold().FontColor(Colors.Grey.Darken2);
                                c.Item().Text(order.CustomerName).SemiBold();
                                c.Item().Text(order.CustomerEmail).FontSize(9);
                            });

                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text(order.IsHomeDelivery ? "HOME DELIVERY ADDRESS" : "COLLECTION POINT & SLOT")
                                    .FontSize(9).SemiBold().FontColor(Colors.Grey.Darken2);
                                c.Item().Text(order.IsHomeDelivery ? (order.DeliveryAddress ?? "-") : order.PickupStoreName).SemiBold();
                                c.Item().Text($"{order.PickupDate:dddd, MMM dd, yyyy} | {order.PickupTimeRange}").FontSize(9);
                            });
                        });

                        if (!string.IsNullOrWhiteSpace(order.CustomerNotes))
                        {
                            col.Item().PaddingTop(10).Text($"Customer Notes: {order.CustomerNotes}").Italic().FontSize(9).FontColor(Colors.Grey.Darken2);
                        }

                        // Order Items Table
                        col.Item().PaddingTop(20).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(4);
                                columns.RelativeColumn(2);
                                columns.ConstantColumn(45);
                                columns.ConstantColumn(70);
                                columns.ConstantColumn(75);
                            });

                            table.Header(header =>
                            {
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).Text("Product").SemiBold();
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).Text("Format").SemiBold();
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).AlignCenter().Text("Qty").SemiBold();
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).AlignRight().Text("Unit Price").SemiBold();
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).AlignRight().Text("Total").SemiBold();
                            });

                            foreach (var item in order.Items)
                            {
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).Text(item.ProductName);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).Text(item.FormatLabel).FontColor(Colors.Grey.Darken1);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).AlignCenter().Text(item.Quantity.ToString());
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).AlignRight().Text($"{item.UnitPriceInclVat:0.00} €");
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).AlignRight().Text($"{item.LineTotalInclVat:0.00} €").SemiBold();
                            }
                        });

                        // Totals
                        col.Item().PaddingTop(15).AlignRight().Width(240).Column(totals =>
                        {
                            totals.Item().Row(r =>
                            {
                                r.RelativeItem().Text("Subtotal (excl. VAT):");
                                r.ConstantItem(80).AlignRight().Text($"{order.SubTotalExclVat:0.00} €");
                            });
                            totals.Item().Row(r =>
                            {
                                r.RelativeItem().Text("VAT:");
                                r.ConstantItem(80).AlignRight().Text($"{order.TotalVat:0.00} €");
                            });

                            if (order.DiscountAmount > 0 && !string.IsNullOrWhiteSpace(order.AppliedPromoCode))
                            {
                                totals.Item().PaddingTop(3).Row(r =>
                                {
                                    r.RelativeItem().Text($"Promo ({order.AppliedPromoCode}):")
                                        .FontColor(Colors.Green.Darken2).SemiBold();
                                    r.ConstantItem(80).AlignRight().Text($"-{order.DiscountAmount:0.00} €")
                                        .FontColor(Colors.Green.Darken2).SemiBold();
                                });
                            }

                            if (order.IsHomeDelivery)
                            {
                                totals.Item().PaddingTop(3).Row(r =>
                                {
                                    r.RelativeItem().Text("Home Delivery:");
                                    r.ConstantItem(80).AlignRight().Text(order.DeliveryFee == 0 ? "FREE" : $"{order.DeliveryFee:0.00} €");
                                });
                            }


                            totals.Item().PaddingTop(5).BorderTop(1).BorderColor(Colors.Grey.Medium).Row(r =>
                            {
                                r.RelativeItem().Text("Total (incl. VAT):").FontSize(12).SemiBold();
                                r.ConstantItem(80).AlignRight().Text($"{order.GrandTotalInclVat:0.00} €").FontSize(12).SemiBold().FontColor(Colors.Blue.Darken2);
                            });
                        });

                    });

                    // Footer
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Thank you for shopping with Collect & Go • Page ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        public async Task<bool> SendOrderReceiptByEmailAsync(int orderId)
        {
            var order = await GetOrderByIdAsync(orderId);
            if (order == null || string.IsNullOrWhiteSpace(order.CustomerEmail))
                return false;

            var pdfBytes = await GenerateOrderPdfAsync(orderId);
            if (pdfBytes == null)
                return false;

            string subject = $"Your Collect & Go Order Receipt - {order.OrderNumber}";
            string htmlBody = $@"
        <div style='font-family: Arial, sans-serif; color: #333; max-width: 600px;'>
            <h2 style='color: #0d6efd;'>Thank you for your order, {order.CustomerName}!</h2>
            <p>Please find attached your official receipt and pickup voucher for order <strong>{order.OrderNumber}</strong>.</p>
            <div style='background-color: #f8f9fa; padding: 15px; border-radius: 6px; margin: 15px 0;'>
                <p style='margin: 4px 0;'><strong>Collection Point:</strong> {order.PickupStoreName}</p>
                <p style='margin: 4px 0;'><strong>Pickup Date:</strong> {order.PickupDate:dddd, MMM dd, yyyy}</p>
                <p style='margin: 4px 0;'><strong>Time Slot:</strong> {order.PickupTimeRange}</p>
                <p style='margin: 4px 0;'><strong>Total (incl. VAT):</strong> {order.GrandTotalInclVat:0.00} €</p>
            </div>
            <p style='font-size: 12px; color: #6c757d;'>Show this voucher when arriving at your Collect & Go pickup point.</p>
        </div>";

            await _emailService.SendEmailWithAttachmentAsync(
                order.CustomerEmail,
                order.CustomerName,
                subject,
                htmlBody,
                pdfBytes,
                $"{order.OrderNumber}.pdf");

            return true;
        }

        public async Task<ReorderResultDto> ReorderAsync(int orderId)
        {
            var result = new ReorderResultDto();
            var (userId, isAdmin) = GetCurrentUser();
            if (!userId.HasValue || isAdmin)
                return result;

            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId.Value);

            if (order == null || !order.Items.Any())
                return result;

            // Load or create the customer's active cart
            var cart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.UserId == userId.Value);

            if (cart == null)
            {
                cart = new Cart { UserId = userId.Value };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
            var productsMap = await _context.Products
                .AsNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            foreach (var item in order.Items)
            {
                if (!productsMap.TryGetValue(item.ProductId, out var product) || !product.IsAvailable)
                {
                    result.UnavailableProducts.Add($"{item.ProductName} ({item.FormatLabel})");
                    continue;
                }

                int maxStock = item.IsPack
                    ? (product.HasPackOption ? (product.PackStockQuantity ?? 0) : 0)
                    : (product.IsSoldByUnit ? product.StockQuantity : 0);

                if (maxStock <= 0)
                {
                    result.UnavailableProducts.Add($"{item.ProductName} ({item.FormatLabel})");
                    continue;
                }

                var existingCartItem = cart.Items.FirstOrDefault(ci => ci.ProductId == item.ProductId && ci.IsPack == item.IsPack);
                int alreadyInCart = existingCartItem?.Quantity ?? 0;
                int spaceLeft = Math.Max(0, maxStock - alreadyInCart);

                if (spaceLeft <= 0)
                {
                    result.UnavailableProducts.Add($"{item.ProductName} ({item.FormatLabel})");
                    continue;
                }

                int qtyToAdd = Math.Min(item.Quantity, spaceLeft);

                if (existingCartItem != null)
                {
                    existingCartItem.Quantity += qtyToAdd;
                }
                else
                {
                    cart.Items.Add(new CartItem
                    {
                        CartId = cart.Id,
                        ProductId = item.ProductId,
                        IsPack = item.IsPack,
                        Quantity = qtyToAdd
                    });
                }

                result.AddedItemsCount += qtyToAdd;

                if (qtyToAdd < item.Quantity)
                {
                    result.UnavailableProducts.Add($"{item.ProductName} (only {qtyToAdd}/{item.Quantity} added due to stock)");
                }
            }

            cart.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            result.Success = result.AddedItemsCount > 0;
            return result;
        }

        public async Task<bool> CancelMyOrderAsync(int orderId)
        {
            var (userId, isAdmin) = GetCurrentUser();
            if (!userId.HasValue || isAdmin)
                return false;

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var order = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.Items)
                    .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId.Value);

                // Only Pending orders can be cancelled by the customer
                if (order == null || order.Status != OrderStatus.Pending)
                    return false;

                var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
                var productsMap = await _context.Products
                    .Where(p => productIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id);

                // Restore deducted stock
                foreach (var item in order.Items)
                {
                    if (productsMap.TryGetValue(item.ProductId, out var product))
                    {
                        if (item.IsPack)
                        {
                            product.PackStockQuantity = (product.PackStockQuantity ?? 0) + item.Quantity;
                        }
                        else
                        {
                            product.StockQuantity += item.Quantity;
                        }
                    }
                }

                // Restore promo code usage counter if a promo code was used
                if (!string.IsNullOrWhiteSpace(order.AppliedPromoCode))
                {
                    var promo = await _context.PromoCodes
                        .FirstOrDefaultAsync(pc => pc.Code == order.AppliedPromoCode);
                    if (promo != null && promo.CurrentUses > 0)
                    {
                        promo.CurrentUses -= 1;
                    }
                }

                // If the order was already paid via Stripe, issue a full refund automatically
                if (order.IsPaid && !string.IsNullOrWhiteSpace(order.StripeSessionId))
                {
                    var stripeClient = new StripeClient(_stripeApiKey);
                    var sessionService = new Stripe.Checkout.SessionService(stripeClient);
                    var session = await sessionService.GetAsync(order.StripeSessionId);

                    if (!string.IsNullOrWhiteSpace(session.PaymentIntentId))
                    {
                        var refundService = new Stripe.RefundService(stripeClient);
                        await refundService.CreateAsync(new Stripe.RefundCreateOptions
                        {
                            PaymentIntent = session.PaymentIntentId,
                            Reason = Stripe.RefundReasons.RequestedByCustomer
                        });

                        order.IsPaid = false;
                    }
                }

                order.Status = OrderStatus.Cancelled;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Send cancellation confirmation email (best-effort)
                if (order.User != null && !string.IsNullOrWhiteSpace(order.User.Email))
                {
                    try
                    {
                        string subject = $"Collect & Go - Order Cancelled ({order.OrderNumber})";
                        string htmlBody = $@"
                    <div style='font-family: Arial, sans-serif; color: #333; max-width: 560px;'>
                        <h2 style='color: #dc3545;'>Order Cancelled</h2>
                        <p>Hello {order.User.FirstName},</p>
                        <p>Your order <strong>{order.OrderNumber}</strong> has been cancelled as requested.</p>
                        {(order.IsPaid ? $"<p>Your payment of <strong>{order.GrandTotalInclVat:0.00} €</strong> will be refunded shortly.</p>" : "")}
                        <p style='font-size: 12px; color: #6c757d;'>Thank you for shopping with Collect & Go.</p>
                    </div>";

                        await _emailService.SendEmailWithAttachmentAsync(
                            order.User.Email,
                            $"{order.User.FirstName} {order.User.LastName}",
                            subject,
                            htmlBody);
                    }
                    catch
                    {
                        // Ignore email failures so cancellation still succeeds
                    }
                }

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<byte[]?> GeneratePickingListPdfAsync(int orderId)
        {
            var (_, isAdmin) = GetCurrentUser();
            if (!isAdmin)
                return null;

            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return null;

            var sortedItems = order.Items
                .Select(i => new
                {
                    Aisle = i.Product?.Category?.Name ?? "Uncategorized",
                    i.ProductName,
                    i.FormatLabel,
                    i.Quantity
                })
                .OrderBy(x => x.Aisle)
                .ThenBy(x => x.ProductName)
                .ToList();

            string customerName = order.User != null ? $"{order.User.FirstName} {order.User.LastName}" : "Customer";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(35);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    // Header
                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("COLLECT & GO • STORE PICKING LIST").FontSize(18).SemiBold().FontColor(Colors.Blue.Darken2);
                            col.Item().Text("Warehouse & Aisle Preparation Sheet").FontSize(10).FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(190).AlignRight().Column(col =>
                        {
                            col.Item().Text($"Order #{order.OrderNumber}").FontSize(13).SemiBold();
                            col.Item().Text($"Status: {order.Status}").FontSize(9).SemiBold();
                            col.Item().Text($"Total Items: {sortedItems.Sum(x => x.Quantity)}").FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                    });

                    // Content
                    page.Content().PaddingVertical(18).Column(col =>
                    {
                        // Pickup / Delivery Box
                        col.Item().Background(Colors.Grey.Lighten4).Padding(10).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("CUSTOMER").FontSize(8).SemiBold().FontColor(Colors.Grey.Darken2);
                                c.Item().Text(customerName).SemiBold();
                                if (!string.IsNullOrWhiteSpace(order.CustomerNotes))
                                {
                                    c.Item().PaddingTop(3).Text($"Note: {order.CustomerNotes}").Italic().FontSize(9).FontColor(Colors.Red.Darken2);
                                }
                            });

                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text(order.IsHomeDelivery ? "HOME DELIVERY" : "PICKUP POINT & SLOT")
                                    .FontSize(8).SemiBold().FontColor(Colors.Grey.Darken2);
                                c.Item().Text(order.IsHomeDelivery ? (order.DeliveryAddress ?? "-") : order.PickupStoreName).SemiBold();
                                c.Item().Text($"{order.PickupDate:dddd, MMM dd, yyyy} | {order.PickupTimeRange}").FontSize(9);
                            });
                        });

                        // Picking Table Grouped/Sorted by Aisle
                        col.Item().PaddingTop(18).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(35);  // Checkbox
                                columns.RelativeColumn(2.2f); // Aisle / Category
                                columns.RelativeColumn(4);    // Product
                                columns.RelativeColumn(2);    // Format
                                columns.ConstantColumn(45);   // Qty
                            });

                            table.Header(header =>
                            {
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).AlignCenter().Text("Pick").SemiBold();
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).Text("Aisle / Category").SemiBold();
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).Text("Product").SemiBold();
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).Text("Format").SemiBold();
                                header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).AlignCenter().Text("Qty").SemiBold();
                            });

                            foreach (var item in sortedItems)
                            {
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).AlignCenter().Text("[   ]").SemiBold();
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).Text(item.Aisle).SemiBold().FontColor(Colors.Blue.Darken2);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).Text(item.ProductName).SemiBold();
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).Text(item.FormatLabel).FontColor(Colors.Grey.Darken1);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).AlignCenter().Text(item.Quantity.ToString()).FontSize(11).SemiBold();
                            }
                        });

                        // Picker Signature Area
                        col.Item().PaddingTop(25).Row(row =>
                        {
                            row.RelativeItem().Text("Prepared by (Picker Initials): _______________________").FontSize(9);
                            row.RelativeItem().AlignRight().Text("Crate / Bag Count: _________").FontSize(9);
                        });
                    });

                    // Footer
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span($"Collect & Go Internal Picking Sheet • Printed {DateTime.Now:MMM dd, yyyy HH:mm} • Page ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        public async Task<byte[]?> GenerateDailyPickingListPdfAsync(DateTime date)
        {
            var (_, isAdmin) = GetCurrentUser();
            if (!isAdmin)
                return null;

            var startOfDay = date.Date;
            var endOfDay = startOfDay.AddDays(1);

            var orders = await _context.Orders
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Category)
                .Where(o => o.PickupDate >= startOfDay
                            && o.PickupDate < endOfDay
                            && o.IsPaid
                            && o.Status != OrderStatus.Cancelled)
                .OrderBy(o => o.PickupTimeRange)
                .ToListAsync();

            if (!orders.Any())
                return null;

            // Automatically transition all Pending orders of the day to Preparing
            bool hasStatusChanges = false;
            foreach (var order in orders.Where(o => o.Status == OrderStatus.Pending))
            {
                order.Status = OrderStatus.Preparing;
                hasStatusChanges = true;
            }

            if (hasStatusChanges)
            {
                await _context.SaveChangesAsync();
            }

            // Group orders by PickupStoreName (each store + "Home Delivery" gets its own PDF)
            var ordersByStore = orders
                .GroupBy(o => string.IsNullOrWhiteSpace(o.PickupStoreName) ? "Store" : o.PickupStoreName.Trim())
                .ToList();

            using var zipStream = new MemoryStream();
            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var storeGroup in ordersByStore)
                {
                    string storeName = storeGroup.Key;
                    var storeOrders = storeGroup.ToList();

                    var consolidatedItems = storeOrders
                        .SelectMany(o => o.Items.Select(i => new
                        {
                            o.OrderNumber,
                            Aisle = i.Product?.Category?.Name ?? "Uncategorized",
                            i.ProductId,
                            i.ProductName,
                            i.FormatLabel,
                            i.Quantity
                        }))
                        .GroupBy(x => new { x.Aisle, x.ProductId, x.ProductName, x.FormatLabel })
                        .Select(g => new
                        {
                            g.Key.Aisle,
                            g.Key.ProductName,
                            g.Key.FormatLabel,
                            TotalQuantity = g.Sum(x => x.Quantity),
                            OrderBreakdown = string.Join(", ", g.Select(x => $"{x.OrderNumber} (x{x.Quantity})"))
                        })
                        .OrderBy(x => x.Aisle)
                        .ThenBy(x => x.ProductName)
                        .ToList();

                    byte[] storePdfBytes = Document.Create(container =>
                    {
                        container.Page(page =>
                        {
                            page.Size(PageSizes.A4);
                            page.Margin(35);
                            page.PageColor(Colors.White);
                            page.DefaultTextStyle(x => x.FontSize(10));

                            page.Header().Row(row =>
                            {
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().Text("COLLECT & GO • STORE PICKING LIST")
                                        .FontSize(16).SemiBold().FontColor(Colors.Blue.Darken2);
                                    col.Item().Text(storeName)
                                        .FontSize(11).SemiBold().FontColor(Colors.Black);
                                    col.Item().Text($"Preparation Date: {startOfDay:dddd, MMM dd, yyyy}")
                                        .FontSize(10).FontColor(Colors.Grey.Darken2);
                                });

                                row.ConstantItem(170).AlignRight().Column(col =>
                                {
                                    col.Item().Text($"Store Orders: {storeOrders.Count}").FontSize(11).SemiBold();
                                    col.Item().Text($"Total Units/Packs: {consolidatedItems.Sum(x => x.TotalQuantity)}")
                                        .FontSize(9).FontColor(Colors.Grey.Darken1);
                                });
                            });

                            page.Content().PaddingVertical(16).Column(col =>
                            {
                                col.Item().Background(Colors.Grey.Lighten4).Padding(10).Column(c =>
                                {
                                    c.Item().Text("ORDERS INCLUDED FOR THIS LOCATION").FontSize(8).SemiBold().FontColor(Colors.Grey.Darken2);
                                    c.Item().PaddingTop(2).Text(string.Join("  •  ", storeOrders.Select(o => $"{o.OrderNumber} ({o.PickupTimeRange})")))
                                        .FontSize(9);
                                });

                                col.Item().PaddingTop(16).Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.ConstantColumn(35);
                                        columns.RelativeColumn(2);
                                        columns.RelativeColumn(3.5f);
                                        columns.RelativeColumn(1.8f);
                                        columns.ConstantColumn(45);
                                    });

                                    table.Header(header =>
                                    {
                                        header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).AlignCenter().Text("Pick").SemiBold();
                                        header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).Text("Aisle").SemiBold();
                                        header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).Text("Product & Order Split").SemiBold();
                                        header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).Text("Format").SemiBold();
                                        header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(5).AlignCenter().Text("Total").SemiBold();
                                    });

                                    foreach (var item in consolidatedItems)
                                    {
                                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).AlignCenter().Text("[   ]").SemiBold();
                                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).Text(item.Aisle).SemiBold().FontColor(Colors.Blue.Darken2);
                                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).Column(pCol =>
                                        {
                                            pCol.Item().Text(item.ProductName).SemiBold();
                                            pCol.Item().Text(item.OrderBreakdown).FontSize(8).FontColor(Colors.Grey.Darken1);
                                        });
                                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).Text(item.FormatLabel).FontColor(Colors.Grey.Darken1);
                                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(7).AlignCenter().Text(item.TotalQuantity.ToString()).FontSize(11).SemiBold();
                                    }
                                });
                            });

                            page.Footer().AlignCenter().Text(x =>
                            {
                                x.Span($"{storeName} • Printed {DateTime.Now:MMM dd, yyyy HH:mm} • Page ");
                                x.CurrentPageNumber();
                                x.Span(" / ");
                                x.TotalPages();
                            });
                        });
                    }).GeneratePdf();

                    // Sanitize store name for valid PDF filename inside the ZIP
                    string safeStoreName = string.Concat(storeName.Take(35).Select(c => char.IsLetterOrDigit(c) ? c : '_')).Trim('_');
                    var zipEntry = archive.CreateEntry($"PickingList_{safeStoreName}_{startOfDay:yyyy-MM-dd}.pdf", CompressionLevel.Fastest);

                    await using var entryStream = zipEntry.Open();
                    await entryStream.WriteAsync(storePdfBytes);
                }
            }

            return zipStream.ToArray();
        }


        public async Task<int> MarkDayAsPreparingAsync(DateTime date)
        {
            var (_, isAdmin) = GetCurrentUser();
            if (!isAdmin)
                return 0;

            var startOfDay = date.Date;
            var endOfDay = startOfDay.AddDays(1);

            var pendingOrders = await _context.Orders
                .Where(o => o.PickupDate >= startOfDay
                            && o.PickupDate < endOfDay
                            && o.IsPaid
                            && o.Status == OrderStatus.Pending)
                .ToListAsync();

            if (!pendingOrders.Any())
                return 0;

            foreach (var order in pendingOrders)
            {
                order.Status = OrderStatus.Preparing;
            }

            await _context.SaveChangesAsync();
            return pendingOrders.Count;
        }

        public async Task<byte[]?> ExportAccountingCsvAsync(DateTime fromDate, DateTime toDate)
        {
            var (_, isAdmin) = GetCurrentUser();
            if (!isAdmin)
                return null;

            var start = fromDate.Date;
            var end = toDate.Date.AddDays(1);

            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Where(o => o.IsPaid
                            && o.Status != OrderStatus.Cancelled
                            && o.CreatedAt >= start
                            && o.CreatedAt < end)
                .OrderBy(o => o.CreatedAt)
                .ToListAsync();

            var sb = new System.Text.StringBuilder();

            // CSV Header (semicolon-separated for direct Excel compatibility in Belgium/Europe)
            sb.AppendLine("OrderNumber;OrderDate;CustomerName;CustomerEmail;FulfillmentType;StoreOrAddress;Status;PromoCode;DiscountAmount;DeliveryFee;SubTotalExclVat;TotalVat;GrandTotalInclVat");

            foreach (var o in orders)
            {
                string customerName = o.User != null ? $"{o.User.FirstName} {o.User.LastName}" : "Unknown";
                string customerEmail = o.User?.Email ?? "";
                string fulfillmentType = o.IsHomeDelivery ? "Home Delivery" : "Store Pickup";
                string location = o.IsHomeDelivery ? (o.DeliveryAddress ?? "") : o.PickupStoreName;

                // Escape semicolons or quotes inside text fields
                string safeName = $"\"{customerName.Replace("\"", "\"\"")}\"";
                string safeLocation = $"\"{location.Replace("\"", "\"\"")}\"";

                sb.AppendLine(string.Join(";",
                    o.OrderNumber,
                    o.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                    safeName,
                    customerEmail,
                    fulfillmentType,
                    safeLocation,
                    o.Status.ToString(),
                    o.AppliedPromoCode ?? "",
                    o.DiscountAmount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                    o.DeliveryFee.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                    o.SubTotalExclVat.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                    o.TotalVat.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                    o.GrandTotalInclVat.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                ));
            }

            // Add summary totals row at the bottom
            sb.AppendLine();
            sb.AppendLine(string.Join(";",
                "TOTAL",
                $"{orders.Count} paid order(s)",
                "", "", "", "", "", "",
                orders.Sum(o => o.DiscountAmount).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                orders.Sum(o => o.DeliveryFee).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                orders.Sum(o => o.SubTotalExclVat).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                orders.Sum(o => o.TotalVat).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                orders.Sum(o => o.GrandTotalInclVat).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
            ));

            // UTF-8 with BOM so Excel displays accents (€, é, è) cleanly
            var utf8WithBom = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
            return utf8WithBom.GetBytes(sb.ToString());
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
                AppliedPromoCode = order.AppliedPromoCode, 
                DiscountAmount = order.DiscountAmount,
                GrandTotalInclVat = order.GrandTotalInclVat,
                CreatedAt = order.CreatedAt,
                IsHomeDelivery = order.IsHomeDelivery,
                DeliveryFee = order.DeliveryFee,
                DeliveryAddress = order.DeliveryAddress,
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