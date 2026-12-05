using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
    {
        public void Configure(EntityTypeBuilder<Promotion> builder)
        {
            builder.ToTable("Promotions");

            builder.HasKey(pr => pr.Id);

            builder.Property(pr => pr.Title)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(pr => pr.DiscountPercentage)
                .HasPrecision(5, 2);

            builder.HasOne(pr => pr.Product)
                .WithMany(p => p.Promotions)
                .HasForeignKey(pr => pr.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
