using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class DeliveryTierConfiguration : IEntityTypeConfiguration<DeliveryTier>
    {
        public void Configure(EntityTypeBuilder<DeliveryTier> builder)
        {
            builder.ToTable("DeliveryTiers");

            builder.HasKey(dt => dt.Id);

            builder.Property(dt => dt.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(dt => dt.MinOrderAmount).HasPrecision(10, 2);
            builder.Property(dt => dt.MaxOrderAmount).HasPrecision(10, 2);
            builder.Property(dt => dt.DeliveryFee).HasPrecision(10, 2);
            builder.Property(dt => dt.IsActive).HasDefaultValue(true);

            // Default seed tiers (Free delivery from 50€)
            builder.HasData(
                new DeliveryTier { Id = 1, Name = "Small Basket (< 25 €)", MinOrderAmount = 0m, MaxOrderAmount = 24.99m, DeliveryFee = 6.95m, IsActive = true },
                new DeliveryTier { Id = 2, Name = "Standard Basket (25 € - 49.99 €)", MinOrderAmount = 25.00m, MaxOrderAmount = 49.99m, DeliveryFee = 4.95m, IsActive = true },
                new DeliveryTier { Id = 3, Name = "Free Home Delivery (50 €+)", MinOrderAmount = 50.00m, MaxOrderAmount = null, DeliveryFee = 0.00m, IsActive = true }
            );
        }
    }
}
