using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(p => p.Brand)
                .HasMaxLength(100);

            builder.Property(p => p.Description)
                .HasMaxLength(1000);

            builder.Property(p => p.ImageUrl)
                .HasMaxLength(255);

            builder.Property(p => p.NutriScore)
                .HasConversion<int>();

            builder.Property(p => p.VatRate)
                .HasPrecision(5, 2);

            builder.Property(p => p.UnitPrice)
                .HasPrecision(10, 2);

            builder.Property(p => p.UnitLabel)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(p => p.PackQuantity)
                .IsRequired(false);

            builder.Property(p => p.PackPrice)
                .HasPrecision(10, 2);

            builder.Property(p => p.PackLabel)
                .HasMaxLength(50);

            builder.Property(p => p.PackStockQuantity)
                .IsRequired(false);

            builder.Property(p => p.StockQuantity)
                .IsRequired();

            builder.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
