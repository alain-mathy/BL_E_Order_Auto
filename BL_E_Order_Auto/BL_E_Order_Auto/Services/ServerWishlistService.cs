using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.DTOs.Promotion;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using BL_E_Order_Auto.Data;

namespace BL_E_Order_Auto.Services
{
    public class ServerWishlistService : IWishlistService
    {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ServerWishlistService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        private int? GetCurrentCustomerId()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true || user.IsInRole("Admin"))
                return null;

            var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(idClaim, out int userId) ? userId : null;
        }

        public async Task<IEnumerable<ProductDto>> GetMyWishlistProductsAsync()
        {
            int? userId = GetCurrentCustomerId();
            if (!userId.HasValue)
                return Enumerable.Empty<ProductDto>();

            var now = DateTime.UtcNow;

            var items = await _context.WishlistItems
                .AsNoTracking()
                .Include(w => w.Product)
                    .ThenInclude(p => p.Category)
                .Include(w => w.Product)
                    .ThenInclude(p => p.Promotions)
                .Where(w => w.UserId == userId.Value && w.Product != null && w.Product.IsAvailable)
                .OrderByDescending(w => w.AddedAt)
                .ToListAsync();

            return items.Select(w => MapProductToDto(w.Product, now)).ToList();
        }

        public async Task<HashSet<int>> GetMyWishlistProductIdsAsync()
        {
            int? userId = GetCurrentCustomerId();
            if (!userId.HasValue)
                return new HashSet<int>();

            var ids = await _context.WishlistItems
                .AsNoTracking()
                .Where(w => w.UserId == userId.Value)
                .Select(w => w.ProductId)
                .ToListAsync();

            return ids.ToHashSet();
        }

        public async Task<bool> ToggleProductAsync(int productId)
        {
            int? userId = GetCurrentCustomerId();
            if (!userId.HasValue)
                return false;

            var existing = await _context.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == userId.Value && w.ProductId == productId);

            if (existing != null)
            {
                _context.WishlistItems.Remove(existing);
                await _context.SaveChangesAsync();
                return false; // Removed from wishlist
            }

            bool productExists = await _context.Products.AnyAsync(p => p.Id == productId && p.IsAvailable);
            if (!productExists)
                return false;

            _context.WishlistItems.Add(new WishlistItem
            {
                UserId = userId.Value,
                ProductId = productId
            });

            await _context.SaveChangesAsync();
            return true; // Added to wishlist
        }

        public async Task<bool> RemoveProductAsync(int productId)
        {
            int? userId = GetCurrentCustomerId();
            if (!userId.HasValue)
                return false;

            var existing = await _context.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == userId.Value && w.ProductId == productId);

            if (existing == null)
                return false;

            _context.WishlistItems.Remove(existing);
            await _context.SaveChangesAsync();
            return true;
        }

        private static ProductDto MapProductToDto(Product product, DateTime now)
        {
            var activePromo = product.Promotions
                .Where(pr => pr.IsActive && pr.StartDate <= now && pr.EndDate >= now)
                .OrderByDescending(pr => pr.DiscountPercentage)
                .FirstOrDefault();

            return new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Brand = product.Brand,
                Description = product.Description,
                ImageUrl = product.ImageUrl,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name ?? string.Empty,
                NutriScore = product.NutriScore,
                VatRate = product.VatRate,
                IsSoldByUnit = product.IsSoldByUnit,
                UnitPrice = product.UnitPrice,
                UnitLabel = product.UnitLabel,
                HasPackOption = product.HasPackOption,
                PackQuantity = product.PackQuantity,
                PackPrice = product.PackPrice,
                PackLabel = product.PackLabel,
                PackStockQuantity = product.PackStockQuantity,
                StockQuantity = product.StockQuantity,
                IsAvailable = product.IsAvailable,
                ActivePromotion = activePromo == null ? null : new PromotionDto
                {
                    Id = activePromo.Id,
                    Title = activePromo.Title,
                    DiscountPercentage = activePromo.DiscountPercentage,
                    StartDate = activePromo.StartDate,
                    EndDate = activePromo.EndDate,
                    IsActive = activePromo.IsActive,
                    ProductId = activePromo.ProductId
                }
            };
        }
    }
}
