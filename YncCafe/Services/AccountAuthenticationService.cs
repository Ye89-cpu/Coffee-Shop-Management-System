
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services
{
    public class AccountAuthenticationService
        : IAccountAuthenticationService
    {
        private readonly CoffeeShopDbContext _context;

        private readonly IPasswordHasher<User> _passwordHasher;

        public AccountAuthenticationService(
            CoffeeShopDbContext context,
            IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }
        // ==========================================
        // LOGIN: ADMIN, STAFF, CUSTOMER
        // ==========================================
        public async Task<User?> AuthenticateAsync(
            string email,
            string password)
        {
            if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
            {
                return null;
            }
            string normalizedEmail =
                email.Trim().ToLowerInvariant();

            // Find user and role
            var user = await _context.Users
                .Include(u => u.Role)
                .SingleOrDefaultAsync(u =>
                    u.Email.ToLower() == normalizedEmail
                );

            // Check user exists
            if (user == null)
            {
                return null;
            }

            // Check account status
            if (!user.IsActive)
            {
                return null;
            }

            // Check role status
            if (user.Role == null || !user.Role.IsActive)
            {
                return null;
            }

            // Verify password hash
            var result = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                password
            );

            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            // Upgrade password hash if required
            if (result ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash =
                    _passwordHasher.HashPassword(user, password);

                await _context.SaveChangesAsync();
            }

            return user;
        }

        // ==========================================
        // REGISTER CUSTOMER
        // ==========================================
        public async Task<User> RegisterCustomerAsync(
        string fullName,
        string email,
        string password)
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(fullName))
            {
                throw new ArgumentException(
                "Full name is required.");
            }
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException(
                "Email is required.");
            }
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException(
                "Password is required.");
            }
            string normalizedEmail =
            email.Trim().ToLowerInvariant();
            // Check duplicate email
            bool emailExists = await _context.Users
            .AnyAsync(u =>
            u.Email.ToLower() == normalizedEmail);
            if (emailExists)
            {
                throw new InvalidOperationException(
                "Email is already registered.");
            }
            // Find active Customer role
            var customerRole = await _context.Roles
            .SingleOrDefaultAsync(r =>
            r.RoleName == "Customer" &&
            r.IsActive);
            if (customerRole == null)
            {
                throw new InvalidOperationException(
                "Customer role does not exist or is inactive.");
            }
            // Create new customer
            var user = new User
            {
                FullName = fullName.Trim(),
                Email = normalizedEmail,
                RoleId = customerRole.RoleId,
                IsActive = true
            };
            // Hash password securely
            user.PasswordHash =
            _passwordHasher.HashPassword(user, password);
            // Save customer
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }
    }
}
