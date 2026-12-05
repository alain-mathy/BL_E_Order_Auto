using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.DTOs.Promotion;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BL_E_Order_Auto.Services
{
    public class ServerProductService : IProductService
    {
        private readonly AppDbContext _context;

        public ServerProductService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ProductDto>> GetAllAsync(int? categoryId = null, bool onlyAvailable = false, bool onlyPromotions = false)
        {
            var now = DateTime.UtcNow;

            var query = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Promotions)
                .AsQueryable();

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (onlyAvailable)
            {
                query = query.Where(p => p.IsAvailable && p.Category.IsActive);
            }

            if (onlyPromotions)
            {
                query = query.Where(p => p.Promotions.Any(pr => pr.IsActive && pr.StartDate <= now && pr.EndDate >= now));
            }

            var products = await query
                .OrderBy(p => p.Name)
                .ToListAsync();

            return products.Select(p => MapToDto(p, now));
        }

        public async Task<ProductDto?> GetByIdAsync(int id)
        {
            var now = DateTime.UtcNow;

            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Promotions)
                .FirstOrDefaultAsync(p => p.Id == id);

            return product == null ? null : MapToDto(product, now);
        }

        public async Task<ProductDto?> CreateAsync(CreateProductDto dto)
        {
            if (!dto.IsSoldByUnit && !dto.HasPackOption)
                return null;

            if (dto.HasPackOption && (!dto.PackQuantity.HasValue || !dto.PackPrice.HasValue))
                return null;

            bool categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
            if (!categoryExists)
                return null;

            var product = new Product
            {
                Name = dto.Name.Trim(),
                Brand = dto.Brand?.Trim(),
                Description = dto.Description?.Trim(),
                ImageUrl = dto.ImageUrl?.Trim(),
                NutriScore = dto.NutriScore,
                VatRate = dto.VatRate,
                IsSoldByUnit = dto.IsSoldByUnit,
                UnitPrice = dto.UnitPrice,
                UnitLabel = dto.UnitLabel.Trim(),
                HasPackOption = dto.HasPackOption,
                PackQuantity = dto.HasPackOption ? dto.PackQuantity : null,
                PackPrice = dto.HasPackOption ? dto.PackPrice : null,
                PackLabel = dto.HasPackOption ? dto.PackLabel?.Trim() : null,
                StockQuantity = dto.StockQuantity,
                PackStockQuantity = dto.HasPackOption ? (dto.PackStockQuantity ?? 0) : null,
                IsAvailable = dto.IsAvailable,
                CategoryId = dto.CategoryId
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return await GetByIdAsync(product.Id);
        }

        public async Task<bool> UpdateAsync(int id, UpdateProductDto dto)
        {
            if (!dto.IsSoldByUnit && !dto.HasPackOption)
                return false;

            if (dto.HasPackOption && (!dto.PackQuantity.HasValue || !dto.PackPrice.HasValue))
                return false;

            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return false;

            bool categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
            if (!categoryExists)
                return false;

            product.Name = dto.Name.Trim();
            product.Brand = dto.Brand?.Trim();
            product.Description = dto.Description?.Trim();
            product.ImageUrl = dto.ImageUrl?.Trim();
            product.NutriScore = dto.NutriScore;
            product.VatRate = dto.VatRate;
            product.IsSoldByUnit = dto.IsSoldByUnit;
            product.UnitPrice = dto.UnitPrice;
            product.UnitLabel = dto.UnitLabel.Trim();
            product.HasPackOption = dto.HasPackOption;
            product.PackQuantity = dto.HasPackOption ? dto.PackQuantity : null;
            product.PackPrice = dto.HasPackOption ? dto.PackPrice : null;
            product.PackLabel = dto.HasPackOption ? dto.PackLabel?.Trim() : null;
            product.StockQuantity = dto.StockQuantity;
            product.PackStockQuantity = dto.HasPackOption ? (dto.PackStockQuantity ?? 0) : null;
            product.IsAvailable = dto.IsAvailable;
            product.CategoryId = dto.CategoryId;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return false;

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }

        private static ProductDto MapToDto(Product product, DateTime now)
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
                NutriScore = product.NutriScore,
                VatRate = product.VatRate,
                IsSoldByUnit = product.IsSoldByUnit,
                UnitPrice = product.UnitPrice,
                UnitLabel = product.UnitLabel,
                HasPackOption = product.HasPackOption,
                PackQuantity = product.PackQuantity,
                PackPrice = product.PackPrice,
                PackLabel = product.PackLabel,
                StockQuantity = product.StockQuantity,
                PackStockQuantity = product.PackStockQuantity,
                IsAvailable = product.IsAvailable,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name ?? string.Empty,
                ActivePromotion = activePromo == null ? null : new PromotionDto
                {
                    Id = activePromo.Id,
                    Title = activePromo.Title,
                    DiscountPercentage = activePromo.DiscountPercentage,
                    StartDate = activePromo.StartDate,
                    EndDate = activePromo.EndDate,
                    IsActive = activePromo.IsActive,
                    ProductId = activePromo.ProductId,
                    ProductName = product.Name
                }
            };
        }
    }
}
