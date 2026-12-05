using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.Promotion;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BL_E_Order_Auto.Services
{
    public class ServerPromotionService : IPromotionService
    {
        private readonly AppDbContext _context;

        public ServerPromotionService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<PromotionDto>> GetAllAsync(bool onlyCurrentlyValid = false)
        {
            var now = DateTime.UtcNow;

            var query = _context.Promotions
                .AsNoTracking()
                .Include(pr => pr.Product)
                .AsQueryable();

            if (onlyCurrentlyValid)
            {
                query = query.Where(pr => pr.IsActive && pr.StartDate <= now && pr.EndDate >= now);
            }

            return await query
                .OrderByDescending(pr => pr.StartDate)
                .Select(pr => new PromotionDto
                {
                    Id = pr.Id,
                    Title = pr.Title,
                    DiscountPercentage = pr.DiscountPercentage,
                    StartDate = pr.StartDate,
                    EndDate = pr.EndDate,
                    IsActive = pr.IsActive,
                    ProductId = pr.ProductId,
                    ProductName = pr.Product.Name
                })
                .ToListAsync();
        }

        public async Task<PromotionDto?> GetByIdAsync(int id)
        {
            return await _context.Promotions
                .AsNoTracking()
                .Include(pr => pr.Product)
                .Where(pr => pr.Id == id)
                .Select(pr => new PromotionDto
                {
                    Id = pr.Id,
                    Title = pr.Title,
                    DiscountPercentage = pr.DiscountPercentage,
                    StartDate = pr.StartDate,
                    EndDate = pr.EndDate,
                    IsActive = pr.IsActive,
                    ProductId = pr.ProductId,
                    ProductName = pr.Product.Name
                })
                .FirstOrDefaultAsync();
        }

        public async Task<PromotionDto?> CreateAsync(CreatePromotionDto dto)
        {
            if (dto.EndDate < dto.StartDate)
                return null;

            var product = await _context.Products.FindAsync(dto.ProductId);
            if (product == null)
                return null;

            var promotion = new Promotion
            {
                Title = dto.Title.Trim(),
                DiscountPercentage = dto.DiscountPercentage,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                IsActive = dto.IsActive,
                ProductId = dto.ProductId
            };

            _context.Promotions.Add(promotion);
            await _context.SaveChangesAsync();

            return new PromotionDto
            {
                Id = promotion.Id,
                Title = promotion.Title,
                DiscountPercentage = promotion.DiscountPercentage,
                StartDate = promotion.StartDate,
                EndDate = promotion.EndDate,
                IsActive = promotion.IsActive,
                ProductId = promotion.ProductId,
                ProductName = product.Name
            };
        }

        public async Task<bool> UpdateAsync(int id, UpdatePromotionDto dto)
        {
            if (dto.EndDate < dto.StartDate)
                return false;

            var promotion = await _context.Promotions.FindAsync(id);
            if (promotion == null)
                return false;

            bool productExists = await _context.Products.AnyAsync(p => p.Id == dto.ProductId);
            if (!productExists)
                return false;

            promotion.Title = dto.Title.Trim();
            promotion.DiscountPercentage = dto.DiscountPercentage;
            promotion.StartDate = dto.StartDate;
            promotion.EndDate = dto.EndDate;
            promotion.IsActive = dto.IsActive;
            promotion.ProductId = dto.ProductId;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var promotion = await _context.Promotions.FindAsync(id);
            if (promotion == null)
                return false;

            _context.Promotions.Remove(promotion);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
