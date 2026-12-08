using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.Delivery;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BL_E_Order_Auto.Services
{
    public class ServerDeliveryService : IDeliveryService
    {
        private readonly AppDbContext _context;

        public ServerDeliveryService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<DeliveryTierDto>> GetAllTiersAsync()
        {
            return await _context.DeliveryTiers
                .AsNoTracking()
                .OrderBy(dt => dt.MinOrderAmount)
                .Select(dt => new DeliveryTierDto
                {
                    Id = dt.Id,
                    Name = dt.Name,
                    MinOrderAmount = dt.MinOrderAmount,
                    MaxOrderAmount = dt.MaxOrderAmount,
                    DeliveryFee = dt.DeliveryFee,
                    IsActive = dt.IsActive
                })
                .ToListAsync();
        }

        public async Task<DeliveryTierDto?> CreateTierAsync(CreateDeliveryTierDto dto)
        {
            if (dto.MaxOrderAmount.HasValue && dto.MaxOrderAmount.Value < dto.MinOrderAmount)
            {
                return null;
            }

            var entity = new DeliveryTier
            {
                Name = dto.Name,
                MinOrderAmount = dto.MinOrderAmount,
                MaxOrderAmount = dto.MaxOrderAmount,
                DeliveryFee = dto.DeliveryFee,
                IsActive = true
            };

            _context.DeliveryTiers.Add(entity);
            await _context.SaveChangesAsync();

            return new DeliveryTierDto
            {
                Id = entity.Id,
                Name = entity.Name,
                MinOrderAmount = entity.MinOrderAmount,
                MaxOrderAmount = entity.MaxOrderAmount,
                DeliveryFee = entity.DeliveryFee,
                IsActive = entity.IsActive
            };
        }

        public async Task<bool> ToggleTierActiveAsync(int id)
        {
            var entity = await _context.DeliveryTiers.FindAsync(id);
            if (entity == null)
                return false;

            entity.IsActive = !entity.IsActive;
            await _context.SaveChangesAsync();
            return true;
        }


        public async Task<bool> DeleteTierAsync(int id)
        {
            var entity = await _context.DeliveryTiers.FindAsync(id);
            if (entity == null) return false;

            _context.DeliveryTiers.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<DeliveryQuoteDto> CalculateDeliveryFeeAsync(decimal orderAmountInclVat)
        {
            var activeTiers = await _context.DeliveryTiers
                .AsNoTracking()
                .Where(dt => dt.IsActive)
                .OrderBy(dt => dt.MinOrderAmount)
                .ToListAsync();

            var freeTier = activeTiers.FirstOrDefault(dt => dt.DeliveryFee <= 0m);
            decimal freeThreshold = freeTier?.MinOrderAmount ?? 50.00m;
            decimal remainingForFree = Math.Max(0m, freeThreshold - orderAmountInclVat);

            var matchedTier = activeTiers.FirstOrDefault(dt =>
                orderAmountInclVat >= dt.MinOrderAmount &&
                (!dt.MaxOrderAmount.HasValue || orderAmountInclVat <= dt.MaxOrderAmount.Value));

            if (matchedTier == null)
            {
                // Default fallback: free >= 50€, otherwise 5.95€
                decimal fallbackFee = orderAmountInclVat >= 50m ? 0m : 5.95m;
                return new DeliveryQuoteDto
                {
                    DeliveryFee = fallbackFee,
                    TierName = fallbackFee == 0m ? "Free Home Delivery" : "Standard Home Delivery",
                    AmountRemainingForFreeDelivery = remainingForFree
                };
            }

            return new DeliveryQuoteDto
            {
                DeliveryFee = matchedTier.DeliveryFee,
                TierName = matchedTier.Name,
                AmountRemainingForFreeDelivery = matchedTier.DeliveryFee <= 0m ? 0m : remainingForFree
            };
        }
    }
}
