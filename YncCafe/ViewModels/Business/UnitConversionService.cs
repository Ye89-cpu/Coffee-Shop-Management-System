
using CoffeeShopTestDb.Data.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class UnitConversionService
    {
        private readonly CoffeeShopBusinessDbContext _context;

        public UnitConversionService(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        // Maximum SQL decimal(18,3)
        public const decimal MaxQuantity =
            999999999999999.999m;

        // Maximum SQL decimal(18,6)
        public const decimal MaxFactor =
            999999999999.999999m;

        public static string NormalizeUnit(string unit)
        {
            return unit.Trim().ToLowerInvariant() switch
            {
                "kg" => "kg",
                "g" => "g",
                "l" => "L",
                "ml" => "ml",
                "pcs" => "pcs",
                "bag" => "bag",
                "bottle" => "bottle",
                "pack" => "pack",
                "box" => "box",
                "carton" => "carton",
                _ => string.Empty
            };
        }

        // Validate conversion rules
        public static string? ValidateConversion(
            string fromUnit,
            string toUnit,
            decimal factor)
        {
            fromUnit = NormalizeUnit(fromUnit);

            toUnit = NormalizeUnit(toUnit);

            if (string.IsNullOrEmpty(fromUnit) ||
                string.IsNullOrEmpty(toUnit))
            {
                return "Invalid measurement unit.";
            }

            if (fromUnit == toUnit)
            {
                return "Conversion is not required for the same unit.";
            }

            if (factor <= 0 ||
                factor > MaxFactor ||
                decimal.Round(factor, 6) != factor)
            {
                return "Factor must be positive with up to 6 decimal places.";
            }

            // Standard measurement conversions
            decimal? expectedFactor =
                (fromUnit, toUnit) switch
                {
                    ("g", "kg") => 0.001m,
                    ("kg", "g") => 1000m,

                    ("ml", "L") => 0.001m,
                    ("L", "ml") => 1000m,

                    _ => null
                };

            if (expectedFactor.HasValue)
            {
                if (factor != expectedFactor.Value)
                {
                    return $"Correct conversion factor is " +
                           $"{expectedFactor.Value:0.######}.";
                }

                return null;
            }

            // Allow item-specific package conversions
            string[] packageUnits =
            {
                "bag",
                "bottle",
                "pack",
                "box",
                "carton"
            };

            string[] baseUnits =
            {
                "kg", "g", "L", "ml", "pcs"
            };

            if (packageUnits.Contains(fromUnit) &&
                baseUnits.Contains(toUnit))
            {
                return null;
            }

            return "These measurement units cannot be converted.";
        }

        // Convert recipe quantity to inventory base unit
        public async Task<decimal> ConvertToBaseAsync(
            int rawItemId,
            int? unitConversionId,
            decimal quantity)
        {
            if (quantity <= 0 ||
                quantity > MaxQuantity ||
                decimal.Round(quantity, 3) != quantity)
            {
                throw new InvalidOperationException(
                    "Invalid input quantity.");
            }

            var rawItem = await _context.RawItems
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RawItemId == rawItemId &&
                    r.IsActive);

            if (rawItem == null)
            {
                throw new InvalidOperationException(
                    "Raw item not found or inactive.");
            }

            // Null conversion means quantity
            // is already expressed in base units
            if (!unitConversionId.HasValue)
            {
                return quantity;
            }

            var conversion = await _context.UnitConversions
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.UnitConversionId ==
                        unitConversionId.Value &&
                    c.RawItemId == rawItemId);

            if (conversion == null)
            {
                throw new InvalidOperationException(
                    "Invalid conversion for this raw item.");
            }

            if (conversion.ToUnit != rawItem.BaseUnit)
            {
                throw new InvalidOperationException(
                    "Conversion does not match the base unit.");
            }

            string? error = ValidateConversion(
                conversion.FromUnit,
                conversion.ToUnit,
                conversion.Factor);

            if (error != null)
                throw new InvalidOperationException(error);

            decimal baseQuantity =
                quantity * conversion.Factor;

            // Inventory supports only 3 decimal places
            if (baseQuantity > MaxQuantity ||
                decimal.Round(baseQuantity, 3)
                    != baseQuantity)
            {
                throw new InvalidOperationException(
                    "Converted quantity exceeds inventory precision.");
            }

            return baseQuantity;
        }
    }
}
