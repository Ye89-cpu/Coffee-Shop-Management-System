
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Models;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services
{
    public static class InitialAdminSeeder
    {
        public static async Task SeedAsync(
            IServiceProvider services,
            IConfiguration configuration)
        {
            using var scope = services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<CoffeeShopDbContext>();

            var passwordHasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<User>>();

            var logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("InitialAdminSeeder");

            // Read User Secrets
            string? fullName =
                configuration["InitialAdmin:FullName"];

            string? email =
                configuration["InitialAdmin:Email"];

            string? password =
                configuration["InitialAdmin:Password"];

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning(
                    "Initial Admin configuration is missing."
                );

                return;
            }

            if (password.Length < 12)
            {
                throw new InvalidOperationException(
                    "Initial Admin password must be at least 12 characters."
                );
            }

            email = email.Trim().ToLowerInvariant();

            // Find Admin Role
            var adminRole = await context.Roles
                .SingleOrDefaultAsync(r =>
                    r.RoleName == "Admin");

            if (adminRole == null)
            {
                throw new InvalidOperationException(
                    "Admin role was not found in Roles table."
                );
            }

            // Do not create duplicate Admin accounts
            bool adminExists = await context.Users
                .AnyAsync(u => u.RoleId == adminRole.RoleId);

            if (adminExists)
            {
                logger.LogInformation(
                    "An Admin account already exists."
                );

                return;
            }

            // Check duplicate email
            bool emailExists = await context.Users
                .AnyAsync(u => u.Email == email);

            if (emailExists)
            {
                throw new InvalidOperationException(
                    "This email is already registered."
                );
            }

            // Create Admin User
            var admin = new User
            {
                FullName = fullName.Trim(),
                Email = email,
                RoleId = adminRole.RoleId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Hash Password
            admin.PasswordHash =
                passwordHasher.HashPassword(
                    admin,
                    password
                );

            // Save to Database
            context.Users.Add(admin);

            await context.SaveChangesAsync();

            logger.LogInformation(
                "Initial Admin account created successfully."
            );
        }
    }
}
