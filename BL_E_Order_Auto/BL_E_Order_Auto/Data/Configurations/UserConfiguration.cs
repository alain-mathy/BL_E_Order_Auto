using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Security;
using BL_E_Order_Auto.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Security.Cryptography;
using System.Text;

namespace BL_E_Order_Auto.Data.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("Users");
            builder.HasKey(u => u.Id);

            builder.Property(u => u.Gender).IsRequired().HasDefaultValue(Gender.None);
            builder.Property(u => u.FirstName).IsRequired().HasMaxLength(100);
            builder.Property(u => u.LastName).IsRequired().HasMaxLength(100);

            builder.Property(u => u.Email).IsRequired().HasMaxLength(256);

            builder.Property(u => u.PasswordHash).IsRequired();

            builder.Property(u => u.DateOfBirth).IsRequired(false);
            
            builder.Property(u => u.Street).HasMaxLength(200).IsRequired(false);
            builder.Property(u => u.HouseNumber).HasMaxLength(20).IsRequired(false);
            builder.Property(u => u.PostalCode).HasMaxLength(20).IsRequired(false);
            builder.Property(u => u.City).HasMaxLength(100).IsRequired(false);

            builder.Property(u => u.CreatedAt).IsRequired().HasDefaultValueSql("GETUTCDATE()");
            builder.Property(u => u.UpdatedAt).IsRequired(false);
            builder.Property(u => u.LastLogin).IsRequired(false);
            builder.Property(u => u.IsDeleted).IsRequired().HasDefaultValue(false);
            builder.Property(u => u.IsEmailConfirmed).IsRequired().HasDefaultValue(false);
            builder.Property(u => u.VerificationCode).HasMaxLength(6).IsRequired(false);
            builder.Property(u => u.VerificationCodeExpiresAt).IsRequired(false);

            builder.HasIndex(u => u.Email).IsUnique();

            // Configure the relationship between User and Role
            builder.HasOne(u => u.Role)
                   .WithMany(r => r.Users)
                   .HasForeignKey(u => u.RoleId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Generate the seed administrator password hash statically during migration creation
            var hasher = new PasswordHasher();
            string adminPasswordHash = GetDeterministicSnapshotHash("Test1234?");

            builder.HasData(new User
            {
                Id = 1,
                RoleId = 1, // References Admin role
                FirstName = "Admin",
                LastName = "System",
                Email = "admin@admin.com",
                PasswordHash = adminPasswordHash,
                Gender = Gender.None,
                CreatedAt = new DateTime(2026, 11, 9, 0, 0, 0, DateTimeKind.Utc),
                IsEmailConfirmed = true
            });
        }

        /// <summary>
        /// Generates a static, deterministic PBKDF2 hash using a fixed salt for seeding stability.
        /// </summary>
        private static string GetDeterministicSnapshotHash(string password)
        {
            // 32-byte fixed static salt exclusively for the seed snapshot
            byte[] staticSalt = Encoding.UTF8.GetBytes("StaticSeedSaltForCollectAndGo123");

            int iterations = 350000;
            int keySize = 64;

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                staticSalt,
                iterations,
                HashAlgorithmName.SHA512,
                keySize);

            return $"{Convert.ToBase64String(staticSalt)}.{Convert.ToBase64String(hash)}";
        }
    }
}
