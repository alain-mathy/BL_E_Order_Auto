using BL_E_Order_Auto.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasIndex(c => c.Name)
                .IsUnique();

            builder.Property(c => c.Description)
                .HasMaxLength(500);

            builder.Property(c => c.ImageUrl)
                .HasMaxLength(255);

            // Seed initial Collect & Go categories
            builder.HasData(
                new Category { Id = 1, Name = "Fruits & Vegetables", Description = "Fresh seasonal fruits and vegetables", IsActive = true },
                new Category { Id = 2, Name = "Bakery & Pastry", Description = "Fresh bread, croissants, and pastries", IsActive = true },
                new Category { Id = 3, Name = "Dairy & Eggs", Description = "Milk, cheese, yogurt, butter, and eggs", IsActive = true },
                new Category { Id = 4, Name = "Meat & Fish", Description = "Fresh meat, poultry, and seafood", IsActive = true },
                new Category { Id = 5, Name = "Beverages", Description = "Water, juices, soft drinks, and coffee", IsActive = true }
            );
        }
    }
}
