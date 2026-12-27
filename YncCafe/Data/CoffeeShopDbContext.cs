
using Microsoft.EntityFrameworkCore;
using CoffeeShopTestDb.Models;
using CoffeeShopTestDb.Models.Customer;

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
        public DbSet<CustomerProfile> CustomerProfiles
        { get; set; } = null!;

        public DbSet<BlogPost> BlogPosts
        { get; set; } = null!;
        public DbSet<ContactMessage> ContactMessages
        { get; set; } = null!;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // =====================================
            // CUSTOMER PROFILE CONFIGURATION
            // =====================================

            modelBuilder.Entity<CustomerProfile>(entity =>
            {
                entity.ToTable("CustomerProfile");

                entity.HasKey(e => e.CustomerProfileId);

                entity.HasIndex(e => e.UserId)
                    .IsUnique();

                entity.Property(e => e.Gender)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(e => e.ProfilePhoto)
                    .HasColumnType("varbinary(max)");

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("SYSDATETIME()");

                entity.HasOne(e => e.User)
                    .WithOne()
                    .HasForeignKey<CustomerProfile>(
                        e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // =====================================
            // BLOG POST CONFIGURATION
            // =====================================

            modelBuilder.Entity<BlogPost>(entity =>
            {
                entity.ToTable("BlogPost");

                entity.HasKey(e => e.BlogPostId);

                entity.HasIndex(e => e.Slug)
                    .IsUnique();

                entity.Property(e => e.CoverImage)
                    .HasColumnType("varbinary(max)");

                entity.Property(e => e.Content)
                    .HasColumnType("nvarchar(max)");

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("SYSDATETIME()");

                entity.HasOne(e => e.Author)
                    .WithMany()
                    .HasForeignKey(e => e.AuthorUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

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

            // ==========================================
            // CONTACT MESSAGE CONFIGURATION
            // ==========================================

            modelBuilder.Entity<ContactMessage>(entity =>
            {
                entity.ToTable("ContactMessage");

                entity.HasKey(x => x.ContactMessageId);

                entity.Property(x => x.Status)
                    .HasDefaultValue("Unread");

                entity.Property(x => x.CreatedAt)
                    .HasDefaultValueSql("SYSDATETIME()");

                entity.HasIndex(x => x.CustomerUserId);

                entity.HasIndex(x => x.CreatedAt);

                entity.HasIndex(x => new
                {
                    x.Status,
                    x.CreatedAt
                });

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(x => x.CustomerUserId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(x => x.HandledByUserId)
                    .OnDelete(DeleteBehavior.NoAction);
            });
        }
    }
}
