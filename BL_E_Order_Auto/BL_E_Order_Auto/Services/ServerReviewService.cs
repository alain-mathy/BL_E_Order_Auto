using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.Enums;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using BL_E_Order_Auto.Data;

namespace BL_E_Order_Auto.Services
{
    public class ServerReviewService : IReviewService
    {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ServerReviewService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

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

        public async Task<ProductReviewsSummaryDto> GetProductReviewsAsync(int productId)
        {
            var (userId, isAdmin) = GetCurrentUser();

            var reviews = await _context.ProductReviews
                .AsNoTracking()
                .Include(r => r.User)
                .Where(r => r.ProductId == productId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ProductReviewDto
                {
                    Id = r.Id,
                    ProductId = r.ProductId,
                    UserId = r.UserId,
                    AuthorName = r.User != null ? $"{r.User.FirstName} {r.User.LastName[0]}." : "Customer",
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            bool canReview = false;
            if (userId.HasValue && !isAdmin)
            {
                bool alreadyReviewed = reviews.Any(r => r.UserId == userId.Value);
                if (!alreadyReviewed)
                {
                    // Customer must have purchased this product in a paid, non-cancelled order
                    canReview = await _context.Orders
                        .AsNoTracking()
                        .AnyAsync(o => o.UserId == userId.Value
                                       && o.IsPaid
                                       && o.Status != OrderStatus.Cancelled
                                       && o.Items.Any(i => i.ProductId == productId));
                }
            }

            return new ProductReviewsSummaryDto
            {
                AverageRating = reviews.Any() ? Math.Round(reviews.Average(r => r.Rating), 1) : 0,
                TotalReviews = reviews.Count,
                CanCurrentUserReview = canReview,
                Reviews = reviews
            };
        }

        public async Task<ProductReviewDto?> SubmitReviewAsync(CreateProductReviewDto dto)
        {
            var (userId, isAdmin) = GetCurrentUser();
            if (!userId.HasValue || isAdmin)
                return null;

            if (dto.Rating < 1 || dto.Rating > 5)
                return null;

            bool hasPurchased = await _context.Orders
                .AsNoTracking()
                .AnyAsync(o => o.UserId == userId.Value
                               && o.IsPaid
                               && o.Status != OrderStatus.Cancelled
                               && o.Items.Any(i => i.ProductId == dto.ProductId));

            if (!hasPurchased)
                return null;

            bool alreadyReviewed = await _context.ProductReviews
                .AnyAsync(r => r.ProductId == dto.ProductId && r.UserId == userId.Value);

            if (alreadyReviewed)
                return null;

            var entity = new ProductReview
            {
                ProductId = dto.ProductId,
                UserId = userId.Value,
                Rating = dto.Rating,
                Comment = dto.Comment?.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.ProductReviews.Add(entity);
            await _context.SaveChangesAsync();

            var author = await _context.Users.FindAsync(userId.Value);

            return new ProductReviewDto
            {
                Id = entity.Id,
                ProductId = entity.ProductId,
                UserId = entity.UserId,
                AuthorName = author != null ? $"{author.FirstName} {author.LastName[0]}." : "Customer",
                Rating = entity.Rating,
                Comment = entity.Comment,
                CreatedAt = entity.CreatedAt
            };
        }

        public async Task<bool> DeleteReviewAsync(int reviewId)
        {
            var (userId, isAdmin) = GetCurrentUser();
            if (!userId.HasValue)
                return false;

            var entity = await _context.ProductReviews.FindAsync(reviewId);
            if (entity == null)
                return false;

            // Only the author or an Admin can delete the review
            if (!isAdmin && entity.UserId != userId.Value)
                return false;

            _context.ProductReviews.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
