using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace BL_E_Order_Auto.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Promotion> Promotions => Set<Promotion>();
        public DbSet<Cart> Carts => Set<Cart>();
        public DbSet<CartItem> CartItems => Set<CartItem>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<PickupPoint> PickupPoints => Set<PickupPoint>();
        public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
        public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
        public DbSet<PromoCode> PromoCodes => Set<PromoCode>();
        public DbSet<DeliveryTier> DeliveryTiers => Set<DeliveryTier>();
        public DbSet<ProductReview> ProductReviews => Set<ProductReview>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Scans and applies all configurations implementing IEntityTypeConfiguration
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        }
    }
}
