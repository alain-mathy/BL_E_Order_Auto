using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.Cart;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BL_E_Order_Auto.Services
{
    public class ServerCartService : ICartService
    {
        public int CurrentItemCount { get; private set; }
        public event Action? OnCartUpdated;

        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ServerCartService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        private int? GetCurrentCustomerId()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true || !user.IsInRole("Customer"))
                return null;

            var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(idClaim, out int userId) ? userId : null;
        }

        public async Task<CartDto> GetCurrentCartAsync()
        {
            int? userId = GetCurrentCustomerId();
            if (!userId.HasValue)
                return new CartDto();

            var now = DateTime.UtcNow;

            var cart = await _context.Carts
                .AsNoTracking()
                .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Promotions)
                .FirstOrDefaultAsync(c => c.UserId == userId.Value);

            if (cart == null)
                return new CartDto();

            var dto = new CartDto { Id = cart.Id };

            foreach (var item in cart.Items.OrderBy(i => i.AddedAt))
            {
                var product = item.Product;
                if (product == null || !product.IsAvailable)
                    continue;

                var activePromo = product.Promotions
                    .Where(pr => pr.IsActive && pr.StartDate <= now && pr.EndDate >= now)
                    .OrderByDescending(pr => pr.DiscountPercentage)
                    .FirstOrDefault();

                decimal originalPrice = item.IsPack
                    ? (product.PackPrice ?? 0m)
                    : product.UnitPrice;

                decimal effectivePrice = activePromo != null
                    ? Math.Round(originalPrice * (1 - activePromo.DiscountPercentage / 100m), 2)
                    : originalPrice;

                int availableStock = item.IsPack
                    ? (product.PackStockQuantity ?? 0)
                    : product.StockQuantity;

                string formatLabel = item.IsPack
                    ? (product.PackLabel ?? $"Pack of {product.PackQuantity}")
                    : product.UnitLabel;

                dto.Items.Add(new CartItemDto
                {
                    Id = item.Id,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Brand = product.Brand,
                    ImageUrl = product.ImageUrl,
                    IsPack = item.IsPack,
                    FormatLabel = formatLabel,
                    Quantity = item.Quantity,
                    AvailableStock = availableStock,
                    VatRate = product.VatRate,
                    OriginalPrice = originalPrice,
                    EffectivePrice = effectivePrice
                });
            }

            CurrentItemCount = dto.Items.Count;
            return dto;
        }

        public async Task<bool> AddItemAsync(AddToCartDto dto)
        {
            int? userId = GetCurrentCustomerId();
            if (!userId.HasValue || dto.Quantity <= 0)
                return false;

            var product = await _context.Products.FindAsync(dto.ProductId);
            if (product == null || !product.IsAvailable)
                return false;

            if (dto.IsPack && (!product.HasPackOption || !product.PackPrice.HasValue))
                return false;

            if (!dto.IsPack && !product.IsSoldByUnit)
                return false;

            int availableStock = dto.IsPack ? (product.PackStockQuantity ?? 0) : product.StockQuantity;
            if (availableStock <= 0)
                return false;

            var cart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.UserId == userId.Value);

            if (cart == null)
            {
                cart = new Cart { UserId = userId.Value };
                _context.Carts.Add(cart);
            }

            var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == dto.ProductId && i.IsPack == dto.IsPack);
            int newQuantity = (existingItem?.Quantity ?? 0) + dto.Quantity;

            if (newQuantity > availableStock)
                return false;

            if (existingItem != null)
            {
                existingItem.Quantity = newQuantity;
            }
            else
            {
                cart.Items.Add(new CartItem
                {
                    ProductId = dto.ProductId,
                    IsPack = dto.IsPack,
                    Quantity = dto.Quantity
                });
            }

            cart.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateItemQuantityAsync(int cartItemId, int quantity)
        {
            int? userId = GetCurrentCustomerId();
            if (!userId.HasValue)
                return false;

            if (quantity <= 0)
                return await RemoveItemAsync(cartItemId);

            var item = await _context.CartItems
                .Include(ci => ci.Cart)
                .Include(ci => ci.Product)
                .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.Cart.UserId == userId.Value);

            if (item == null || item.Product == null)
                return false;

            int availableStock = item.IsPack ? (item.Product.PackStockQuantity ?? 0) : item.Product.StockQuantity;
            if (quantity > availableStock)
                return false;

            item.Quantity = quantity;
            item.Cart.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveItemAsync(int cartItemId)
        {
            int? userId = GetCurrentCustomerId();
            if (!userId.HasValue)
                return false;

            var item = await _context.CartItems
                .Include(ci => ci.Cart)
                .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.Cart.UserId == userId.Value);

            if (item == null)
                return false;

            item.Cart.UpdatedAt = DateTime.UtcNow;
            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ClearCartAsync()
        {
            int? userId = GetCurrentCustomerId();
            if (!userId.HasValue)
                return false;

            var cart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.UserId == userId.Value);

            if (cart == null)
                return true;

            _context.CartItems.RemoveRange(cart.Items);
            cart.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
