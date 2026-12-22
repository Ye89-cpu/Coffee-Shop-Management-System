
using Microsoft.EntityFrameworkCore;
using CoffeeShopTestDb.Models;

namespace CoffeeShopTestDb.Data
{
    public class CoffeeShopDbContext : DbContext
    {
        public CoffeeShopDbContext(
            DbContextOptions<CoffeeShopDbContext> options)
            : base(options)
        {
        }

        public DbSet<Role> Roles { get; set; } = null!;

        public DbSet<User> Users { get; set; } = null!;

        public DbSet<CustomerLoyalty> CustomerLoyalties
        { get; set; }

        public DbSet<PointTransaction> PointTransactions
        { get; set; }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ROLE CONFIGURATION
            modelBuilder.Entity<Role>(entity =>
            {
                entity.ToTable("Roles");

                entity.HasKey(r => r.RoleId);

                entity.HasIndex(r => r.RoleName)
                    .IsUnique();

                entity.Property(r => r.RoleName)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasData(
                    new Role
                    {
                        RoleId = 1,
                        RoleName = "Admin",
                        Description = "System Administrator",
                        IsActive = true
                    },
                    new Role
                    {
                        RoleId = 2,
                        RoleName = "Cashier",
                        Description = "Cashier User",
                        IsActive = true
                    }
                );
            });

            // USER CONFIGURATION
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");

                entity.HasKey(u => u.UserId);

                entity.HasIndex(u => u.Email)
                    .IsUnique();

                entity.Property(u => u.FullName)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(u => u.Email)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(u => u.PasswordHash)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(u => u.CreatedAt)
                    .HasDefaultValueSql("GETDATE()");

                entity.HasOne(u => u.Role)
                    .WithMany(r => r.Users)
                    .HasForeignKey(u => u.RoleId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
