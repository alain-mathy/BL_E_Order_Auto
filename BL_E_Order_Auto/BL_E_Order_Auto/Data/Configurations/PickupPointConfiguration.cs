using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class PickupPointConfiguration : IEntityTypeConfiguration<PickupPoint>
    {
        public void Configure(EntityTypeBuilder<PickupPoint> builder)
        {
            builder.ToTable("PickupPoints");

            builder.HasKey(pp => pp.Id);

            builder.Property(pp => pp.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(pp => pp.StreetAddress)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(pp => pp.PostalCode)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(pp => pp.City)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(pp => pp.OpeningHours)
                .HasMaxLength(150);

            builder.Property(pp => pp.IsActive)
                .IsRequired()
                .HasDefaultValue(true);
        }
    }
}
