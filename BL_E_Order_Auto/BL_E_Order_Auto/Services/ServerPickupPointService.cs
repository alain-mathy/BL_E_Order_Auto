using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.PickupPoints;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BL_E_Order_Auto.Services
{
    public class ServerPickupPointService : IPickupPointService
    {
        private readonly AppDbContext _context;

        public ServerPickupPointService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<PickupPointDto>> GetAllAsync(bool onlyActive = false)
        {
            var query = _context.PickupPoints
                .AsNoTracking()
                .Include(pp => pp.TimeSlots);

            var filtered = onlyActive ? query.Where(pp => pp.IsActive) : query;

            return await filtered
                .OrderBy(pp => pp.City)
                .ThenBy(pp => pp.Name)
                .Select(pp => new PickupPointDto
                {
                    Id = pp.Id,
                    Name = pp.Name,
                    StreetAddress = pp.StreetAddress,
                    PostalCode = pp.PostalCode,
                    City = pp.City,
                    OpeningHours = pp.OpeningHours,
                    IsActive = pp.IsActive,
                    TimeSlots = pp.TimeSlots
                        .Where(ts => !onlyActive || ts.IsActive)
                        .OrderBy(ts => ts.TimeRange)
                        .Select(ts => new TimeSlotDto
                        {
                            Id = ts.Id,
                            PickupPointId = ts.PickupPointId,
                            TimeRange = ts.TimeRange,
                            MaxOrders = ts.MaxOrders,
                            IsActive = ts.IsActive
                        })
                        .ToList()
                })
                .ToListAsync();
        }


        public async Task<PickupPointDto?> GetByIdAsync(int id)
        {
            return await _context.PickupPoints
                .AsNoTracking()
                .Where(pp => pp.Id == id)
                .Select(pp => new PickupPointDto
                {
                    Id = pp.Id,
                    Name = pp.Name,
                    StreetAddress = pp.StreetAddress,
                    PostalCode = pp.PostalCode,
                    City = pp.City,
                    OpeningHours = pp.OpeningHours,
                    IsActive = pp.IsActive
                })
                .FirstOrDefaultAsync();
        }

        public async Task<PickupPointDto?> CreateAsync(CreatePickupPointDto dto)
        {
            var entity = new PickupPoint
            {
                Name = dto.Name.Trim(),
                StreetAddress = dto.StreetAddress.Trim(),
                PostalCode = dto.PostalCode.Trim(),
                City = dto.City.Trim(),
                OpeningHours = dto.OpeningHours?.Trim(),
                IsActive = dto.IsActive
            };

            _context.PickupPoints.Add(entity);
            await _context.SaveChangesAsync();

            return new PickupPointDto
            {
                Id = entity.Id,
                Name = entity.Name,
                StreetAddress = entity.StreetAddress,
                PostalCode = entity.PostalCode,
                City = entity.City,
                OpeningHours = entity.OpeningHours,
                IsActive = entity.IsActive
            };
        }

        public async Task<bool> UpdateAsync(int id, UpdatePickupPointDto dto)
        {
            var entity = await _context.PickupPoints.FindAsync(id);
            if (entity == null)
                return false;

            entity.Name = dto.Name.Trim();
            entity.StreetAddress = dto.StreetAddress.Trim();
            entity.PostalCode = dto.PostalCode.Trim();
            entity.City = dto.City.Trim();
            entity.OpeningHours = dto.OpeningHours?.Trim();
            entity.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var entity = await _context.PickupPoints.FindAsync(id);
            if (entity == null)
                return false;

            _context.PickupPoints.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<TimeSlotDto?> AddTimeSlotAsync(CreateTimeSlotDto dto)
        {
            bool storeExists = await _context.PickupPoints.AnyAsync(pp => pp.Id == dto.PickupPointId);
            if (!storeExists)
                return null;

            string normalizedRange = dto.TimeRange.Trim();
            bool duplicate = await _context.TimeSlots
                .AnyAsync(ts => ts.PickupPointId == dto.PickupPointId && ts.TimeRange == normalizedRange);

            if (duplicate)
                return null;

            var slot = new TimeSlot
            {
                PickupPointId = dto.PickupPointId,
                TimeRange = normalizedRange,
                MaxOrders = dto.MaxOrders,
                IsActive = dto.IsActive
            };

            _context.TimeSlots.Add(slot);
            await _context.SaveChangesAsync();

            return new TimeSlotDto
            {
                Id = slot.Id,
                PickupPointId = slot.PickupPointId,
                TimeRange = slot.TimeRange,
                MaxOrders = slot.MaxOrders,
                IsActive = slot.IsActive
            };
        }

        public async Task<bool> DeleteTimeSlotAsync(int timeSlotId)
        {
            var slot = await _context.TimeSlots.FindAsync(timeSlotId);
            if (slot == null)
                return false;

            _context.TimeSlots.Remove(slot);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<TimeSlotAvailabilityDto>> GetSlotAvailabilityAsync(int pickupPointId, DateTime date)
        {
            var store = await _context.PickupPoints
                .AsNoTracking()
                .Include(pp => pp.TimeSlots)
                .FirstOrDefaultAsync(pp => pp.Id == pickupPointId && pp.IsActive);

            if (store == null)
                return Enumerable.Empty<TimeSlotAvailabilityDto>();

            var targetDate = date.Date;
            string storeDisplayLabel = $"{store.Name} ({store.StreetAddress}, {store.PostalCode} {store.City})";

            // Count active (non-cancelled) orders per time range for this store and date
            var bookedCounts = await _context.Orders
                .AsNoTracking()
                .Where(o => o.PickupStoreName == storeDisplayLabel
                            && o.PickupDate == targetDate
                            && o.Status != Shared.Enums.OrderStatus.Cancelled)
                .GroupBy(o => o.PickupTimeRange)
                .Select(g => new { TimeRange = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.TimeRange, x => x.Count);

            return store.TimeSlots
                .Where(ts => ts.IsActive)
                .OrderBy(ts => ts.TimeRange)
                .Select(ts => new TimeSlotAvailabilityDto
                {
                    TimeSlotId = ts.Id,
                    TimeRange = ts.TimeRange,
                    MaxOrders = ts.MaxOrders,
                    BookedOrders = bookedCounts.TryGetValue(ts.TimeRange, out int count) ? count : 0
                })
                .ToList();
        }

    }
}
