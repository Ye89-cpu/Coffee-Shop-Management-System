using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;
using System.Globalization;

namespace CoffeeShopTestDb.Services;

public static class CustomerLink
{
    private static ITimeLimitedDataProtector Protector(IDataProtectionProvider provider)
        => provider.CreateProtector("YncCafe.Admin.Customer.v1").ToTimeLimitedDataProtector();

    public static string Encode(IDataProtectionProvider provider, int id)
        => Protector(provider).Protect(id.ToString(CultureInfo.InvariantCulture), TimeSpan.FromHours(8));

    public static bool TryRead(IDataProtectionProvider provider, string? key, out int id)
    {
        id = 0;
        if (string.IsNullOrWhiteSpace(key) || key.Length > 1024) return false;
        try
        {
            return int.TryParse(Protector(provider).Unprotect(key), NumberStyles.None,
                CultureInfo.InvariantCulture, out id) && id > 0;
        }
        catch (Exception e) when (e is CryptographicException or FormatException)
        {
            return false;
        }
    }
}
