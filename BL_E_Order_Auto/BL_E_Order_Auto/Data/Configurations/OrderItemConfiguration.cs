using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.ToTable("OrderItems");

            builder.HasKey(oi => oi.Id);

            builder.Property(oi => oi.ProductName)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(oi => oi.FormatLabel)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(oi => oi.UnitPriceInclVat)
                .HasPrecision(10, 2);

            builder.Property(oi => oi.VatRate)
                .HasPrecision(5, 2);

            builder.Property(oi => oi.LineTotalInclVat)
                .HasPrecision(10, 2);

            builder.HasOne(oi => oi.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
