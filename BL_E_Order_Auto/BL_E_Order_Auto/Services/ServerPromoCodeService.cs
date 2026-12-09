using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.PromoCode;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BL_E_Order_Auto.Services
{
    public class ServerPromoCodeService : IPromoCodeService
    {
        private readonly AppDbContext _context;

        public ServerPromoCodeService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<PromoCodeDto>> GetAllAsync()
        {
            return await _context.PromoCodes
                .AsNoTracking()
                .OrderByDescending(pc => pc.Id)
                .Select(pc => new PromoCodeDto
                {
                    Id = pc.Id,
                    Code = pc.Code,
                    Description = pc.Description,
                    DiscountPercentage = pc.DiscountPercentage,
                    FixedDiscountAmount = pc.FixedDiscountAmount,
                    MinimumOrderAmount = pc.MinimumOrderAmount,
                    ValidFrom = pc.ValidFrom,
                    ValidUntil = pc.ValidUntil,
                    MaxUses = pc.MaxUses,
                    CurrentUses = pc.CurrentUses,
                    IsActive = pc.IsActive
                })
                .ToListAsync();
        }

        public async Task<PromoCodeDto?> CreateAsync(CreatePromoCodeDto dto)
        {
            string normalizedCode = dto.Code.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(normalizedCode))
                return null;

            if (dto.DiscountPercentage <= 0 && dto.FixedDiscountAmount <= 0)
                return null;

            bool exists = await _context.PromoCodes.AnyAsync(pc => pc.Code == normalizedCode);
            if (exists)
                return null;

            var entity = new PromoCode
            {
                Code = normalizedCode,
                Description = dto.Description?.Trim(),
                DiscountPercentage = dto.DiscountPercentage,
                FixedDiscountAmount = dto.FixedDiscountAmount,
                MinimumOrderAmount = dto.MinimumOrderAmount,
                ValidFrom = dto.ValidFrom.Date,
                ValidUntil = dto.ValidUntil.Date.AddDays(1).AddTicks(-1),
                MaxUses = dto.MaxUses,
                IsActive = dto.IsActive
            };

            _context.PromoCodes.Add(entity);
            await _context.SaveChangesAsync();

            return new PromoCodeDto
            {
                Id = entity.Id,
                Code = entity.Code,
                Description = entity.Description,
                DiscountPercentage = entity.DiscountPercentage,
                FixedDiscountAmount = entity.FixedDiscountAmount,
                MinimumOrderAmount = entity.MinimumOrderAmount,
                ValidFrom = entity.ValidFrom,
                ValidUntil = entity.ValidUntil,
                MaxUses = entity.MaxUses,
                CurrentUses = entity.CurrentUses,
                IsActive = entity.IsActive
            };
        }

        public async Task<bool> ToggleActiveAsync(int id)
        {
            var entity = await _context.PromoCodes.FindAsync(id);
            if (entity == null) return false;

            entity.IsActive = !entity.IsActive;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var entity = await _context.PromoCodes.FindAsync(id);
            if (entity == null) return false;

            _context.PromoCodes.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<PromoCodeValidationResultDto> ValidateCodeAsync(string code, decimal cartTotalInclVat)
        {
            string normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(normalizedCode))
            {
                return new PromoCodeValidationResultDto { IsValid = false, Message = "Please enter a promo code." };
            }

            var promo = await _context.PromoCodes
                .AsNoTracking()
                .FirstOrDefaultAsync(pc => pc.Code == normalizedCode);

            if (promo == null || !promo.IsActive)
            {
                return new PromoCodeValidationResultDto { IsValid = false, Message = "Invalid or inactive promo code." };
            }

            var now = DateTime.UtcNow;
            if (now < promo.ValidFrom || now > promo.ValidUntil)
            {
                return new PromoCodeValidationResultDto
                {
                    IsValid = false,
                    Message = $"This promo code expired on {promo.ValidUntil.ToLocalTime():MMM dd, yyyy}."
                };
            }

            if (promo.MaxUses.HasValue && promo.CurrentUses >= promo.MaxUses.Value)
            {
                return new PromoCodeValidationResultDto { IsValid = false, Message = "This promo code has reached its usage limit." };
            }

            if (cartTotalInclVat < promo.MinimumOrderAmount)
            {
                return new PromoCodeValidationResultDto
                {
                    IsValid = false,
                    Message = $"Minimum order of {promo.MinimumOrderAmount:0.00} € required for this code."
                };
            }

            decimal discount = promo.DiscountPercentage > 0
                ? Math.Round(cartTotalInclVat * (promo.DiscountPercentage / 100m), 2, MidpointRounding.AwayFromZero)
                : promo.FixedDiscountAmount;

            // Discount cannot exceed the cart total
            discount = Math.Min(discount, cartTotalInclVat);

            return new PromoCodeValidationResultDto
            {
                IsValid = true,
                Code = promo.Code,
                DiscountAmount = discount,
                Message = $"Promo code {promo.Code} applied (-{discount:0.00} €)!"
            };
        }
    }
}
