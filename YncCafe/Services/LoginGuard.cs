using CoffeeShopTestDb.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;

namespace CoffeeShopTestDb.Services;

// One app instance. Only existing, active users can allocate counters.
internal static class LoginGuard
{
    internal const string Message = "Sign-in failed. After 3 incorrect passwords, wait 5 minutes before trying again.";
    private static readonly MemoryCache Attempts = new(new MemoryCacheOptions());
    private static readonly object[] Gates = Enumerable.Range(0, 128).Select(_ => new object()).ToArray();

    internal static PasswordVerificationResult Verify(IPasswordHasher<User> hasher, User user, string password)
    {
        var id = user.UserId;
        lock (Gates[(int)((uint)id % (uint)Gates.Length)])
        {
            var failures = Attempts.Get<int>(id);
            if (failures >= 3) return PasswordVerificationResult.Failed;
            var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
                Attempts.Set(id, failures + 1, TimeSpan.FromMinutes(5));
            else
                Attempts.Remove(id);
            return result;
        }
    }
}
