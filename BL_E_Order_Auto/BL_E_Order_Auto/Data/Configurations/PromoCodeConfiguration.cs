using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class PromoCodeConfiguration : IEntityTypeConfiguration<PromoCode>
    {
        public void Configure(EntityTypeBuilder<PromoCode> builder)
        {
            builder.ToTable("PromoCodes");

            builder.HasKey(pc => pc.Id);

            builder.Property(pc => pc.Code)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(pc => pc.Code)
                .IsUnique();

            builder.Property(pc => pc.Description).HasMaxLength(200);
            builder.Property(pc => pc.DiscountPercentage).HasPrecision(5, 2);
            builder.Property(pc => pc.FixedDiscountAmount).HasPrecision(10, 2);
            builder.Property(pc => pc.MinimumOrderAmount).HasPrecision(10, 2);
            builder.Property(pc => pc.IsActive).HasDefaultValue(true);
        }
    }
}
