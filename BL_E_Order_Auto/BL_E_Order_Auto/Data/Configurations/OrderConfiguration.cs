using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.ToTable("Orders");

            builder.HasKey(o => o.Id);

            builder.Property(o => o.OrderNumber)
                .IsRequired()
                .HasMaxLength(30);

            builder.HasIndex(o => o.OrderNumber)
                .IsUnique();

            builder.Property(o => o.Status)
                .HasConversion<int>();

            builder.Property(o => o.PickupStoreName)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(o => o.PickupTimeRange)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(o => o.CustomerNotes)
                .HasMaxLength(500);

            builder.Property(o => o.SubTotalExclVat)
                .HasPrecision(10, 2);

            builder.Property(o => o.TotalVat)
                .HasPrecision(10, 2);

            builder.Property(o => o.GrandTotalInclVat)
                .HasPrecision(10, 2);

            builder.Property(o => o.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            builder.Property(o => o.IsPaid)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(o => o.StripeSessionId)
                .HasMaxLength(255);

            builder.Property(o => o.AppliedPromoCode).HasMaxLength(50);

            builder.Property(o => o.DiscountAmount).HasPrecision(10, 2);

            builder.Property(o => o.DeliveryFee).HasPrecision(10, 2);

            builder.Property(o => o.DeliveryAddress).HasMaxLength(300);
            
            builder.HasOne(o => o.User)
                .WithMany()
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

        }
    }
}
