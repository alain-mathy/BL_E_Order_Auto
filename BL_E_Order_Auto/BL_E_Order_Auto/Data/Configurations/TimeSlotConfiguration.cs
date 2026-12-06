using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class TimeSlotConfiguration : IEntityTypeConfiguration<TimeSlot>
    {
        public void Configure(EntityTypeBuilder<TimeSlot> builder)
        {
            builder.ToTable("TimeSlots");

            builder.HasKey(ts => ts.Id);

            builder.Property(ts => ts.TimeRange)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(ts => ts.MaxOrders)
                .IsRequired()
                .HasDefaultValue(15);

            builder.Property(ts => ts.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            // Prevent duplicate time ranges within the same store
            builder.HasIndex(ts => new { ts.PickupPointId, ts.TimeRange })
                .IsUnique();

            builder.HasOne(ts => ts.PickupPoint)
                .WithMany(pp => pp.TimeSlots)
                .HasForeignKey(ts => ts.PickupPointId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
