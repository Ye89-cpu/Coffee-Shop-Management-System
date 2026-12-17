using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Features.UnitConversion.Contracts;
using Coffee_Shop_Management_System.Models.CoffeeShop;
using Microsoft.EntityFrameworkCore;
using UnitConversionEntity = Coffee_Shop_Management_System.Models.CoffeeShop.UnitConversion;

namespace Coffee_Shop_Management_System.Services.UnitConversion
{
    public class UnitConversionService : IUnitConversionService
    {
        private readonly CoffeeShopDbContext _context;

        public UnitConversionService(CoffeeShopDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<UnitConversionResult>> GetAllAsync()
        {
            return await _context.UnitConversions
                .AsNoTracking()
                .Include(x => x.RawItem)
                .OrderBy(x => x.RawItem.Name)
                .ThenBy(x => x.FromUnit)
                .ThenBy(x => x.ToUnit)
                .Select(x => new UnitConversionResult
                {
                    UnitConversionId = x.UnitConversionId,
                    RawItemId = x.RawItemId,
                    RawItemName = x.RawItem.Name,
                    FromUnit = x.FromUnit,
                    ToUnit = x.ToUnit,
                    Factor = x.Factor
                })
                .ToListAsync();
        }

        public async Task<UnitConversionResult?> GetByIdAsync(int id)
        {
            return await _context.UnitConversions
                .AsNoTracking()
                .Include(x => x.RawItem)
                .Where(x => x.UnitConversionId == id)
                .Select(x => new UnitConversionResult
                {
                    UnitConversionId = x.UnitConversionId,
                    RawItemId = x.RawItemId,
                    RawItemName = x.RawItem.Name,
                    FromUnit = x.FromUnit,
                    ToUnit = x.ToUnit,
                    Factor = x.Factor
                })
                .FirstOrDefaultAsync();
        }

        public async Task<IReadOnlyList<RawItemUnitOption>> GetRawItemsAsync()
        {
            return await _context.RawItems
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.Name)
                .Select(x => new RawItemUnitOption
                {
                    RawItemId = x.RawItemId,
                    Name = x.Name,
                    BaseUnit = x.BaseUnit
                })
                .ToListAsync();
        }

        public async Task<UnitConversionCreateResult> CreateAsync(UnitConversionRequest request)
        {
            var validation = await ValidateAsync(request);
            if (validation != null)
            {
                return UnitConversionCreateResult.Failed(validation);
            }

            var entity = new UnitConversionEntity
            {
                RawItemId = request.RawItemId,
                FromUnit = Normalize(request.FromUnit),
                ToUnit = Normalize(request.ToUnit),
                Factor = request.Factor
            };

            _context.UnitConversions.Add(entity);
            await _context.SaveChangesAsync();

            return UnitConversionCreateResult.Successful(entity.UnitConversionId);
        }

        public async Task<UnitConversionCreateResult> UpdateAsync(int id, UnitConversionRequest request)
        {
            var entity = await _context.UnitConversions.FindAsync(id);
            if (entity == null)
            {
                return UnitConversionCreateResult.Failed("Unit conversion was not found.");
            }

            var validation = await ValidateAsync(request, id);
            if (validation != null)
            {
                return UnitConversionCreateResult.Failed(validation);
            }

            entity.RawItemId = request.RawItemId;
            entity.FromUnit = Normalize(request.FromUnit);
            entity.ToUnit = Normalize(request.ToUnit);
            entity.Factor = request.Factor;

            await _context.SaveChangesAsync();
            return UnitConversionCreateResult.Successful(entity.UnitConversionId);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var entity = await _context.UnitConversions.FindAsync(id);
            if (entity == null)
            {
                return false;
            }

            _context.UnitConversions.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<ConversionResult> ConvertAsync(ConversionRequest request)
        {
            var value = request.Value;
            var fromUnit = Normalize(request.FromUnit);
            var toUnit = Normalize(request.ToUnit);

            if (value < 0)
            {
                return ConversionResult.Failed("Value cannot be negative.");
            }

            if (string.IsNullOrWhiteSpace(fromUnit) || string.IsNullOrWhiteSpace(toUnit))
            {
                return ConversionResult.Failed("FromUnit and ToUnit are required.");
            }

            if (fromUnit == toUnit)
            {
                return ConversionResult.Successful(value, fromUnit, toUnit, 1m, "No conversion required.");
            }

            var conversions = await _context.UnitConversions
                .AsNoTracking()
                .Where(x => x.RawItemId == request.RawItemId)
                .ToListAsync();

            var path = FindConversionPath(conversions, fromUnit, toUnit);
            if (path == null)
            {
                return ConversionResult.Failed(
                    $"No conversion is configured from '{request.FromUnit}' to '{request.ToUnit}' for this raw item.");
            }

            var convertedValue = value;
            var overallFactor = 1m;
            foreach (var step in path)
            {
                convertedValue = step.Direction == ConversionDirection.Forward
                    ? convertedValue * step.Conversion.Factor
                    : convertedValue / step.Conversion.Factor;

                overallFactor = step.Direction == ConversionDirection.Forward
                    ? overallFactor * step.Conversion.Factor
                    : overallFactor / step.Conversion.Factor;
            }

            return ConversionResult.Successful(convertedValue, fromUnit, toUnit, overallFactor);
        }

        public decimal ConvertUnits(decimal value, IUnitConversionService.Unit fromUnit,
            IUnitConversionService.Unit toUnit)
        {
            if (fromUnit == toUnit)
            {
                return value;
            }

            return (fromUnit, toUnit) switch
            {
                (IUnitConversionService.Unit.Gram, IUnitConversionService.Unit.Milligram) => value * 1000m,
                (IUnitConversionService.Unit.Milligram, IUnitConversionService.Unit.Gram) => value / 1000m,
                (IUnitConversionService.Unit.Liter, IUnitConversionService.Unit.Milliliter) => value * 1000m,
                (IUnitConversionService.Unit.Milliliter, IUnitConversionService.Unit.Liter) => value / 1000m,
                _ => value
            };
        }

        public bool IsAmountValid(decimal neededAmount, decimal quantityOnHand)
        {
            return neededAmount >= 0 && neededAmount <= quantityOnHand;
        }

        private async Task<string?> ValidateAsync(UnitConversionRequest request, int? excludedId = null)
        {
            if (request.RawItemId <= 0)
            {
                return "Raw item is required.";
            }

            if (!await _context.RawItems.AnyAsync(x => x.RawItemId == request.RawItemId))
            {
                return "Raw item was not found.";
            }

            var fromUnit = Normalize(request.FromUnit);
            var toUnit = Normalize(request.ToUnit);

            if (string.IsNullOrWhiteSpace(fromUnit) || string.IsNullOrWhiteSpace(toUnit))
            {
                return "FromUnit and ToUnit are required.";
            }

            if (fromUnit == toUnit)
            {
                return "FromUnit and ToUnit must be different.";
            }

            if (request.Factor <= 0)
            {
                return "Factor must be greater than zero.";
            }

            var duplicateExists = await _context.UnitConversions.AnyAsync(x =>
                x.RawItemId == request.RawItemId &&
                x.FromUnit.ToLower() == fromUnit &&
                x.ToUnit.ToLower() == toUnit &&
                (!excludedId.HasValue || x.UnitConversionId != excludedId.Value));

            if (duplicateExists)
            {
                return "This conversion already exists for the raw item.";
            }

            return null;
        }

        private static List<ConversionPathStep>? FindConversionPath(
            IReadOnlyList<UnitConversionEntity> conversions,
            string fromUnit,
            string toUnit)
        {
            var queue = new Queue<string>();
            var visited = new Dictionary<string, ConversionPathStep?>(StringComparer.OrdinalIgnoreCase);
            var parent = new Dictionary<string, ConversionPathStep>(StringComparer.OrdinalIgnoreCase);

            queue.Enqueue(fromUnit);
            visited[fromUnit] = null;

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current.Equals(toUnit, StringComparison.OrdinalIgnoreCase))
                {
                    var path = new List<ConversionPathStep>();
                    var cursor = current;

                    while (!cursor.Equals(fromUnit, StringComparison.OrdinalIgnoreCase))
                    {
                        var step = parent[cursor];
                        path.Add(step);
                        cursor = step.Direction == ConversionDirection.Forward
                            ? Normalize(step.Conversion.FromUnit)
                            : Normalize(step.Conversion.ToUnit);
                    }

                    path.Reverse();
                    return path;
                }

                foreach (var conversion in conversions)
                {
                    var conversionFrom = Normalize(conversion.FromUnit);
                    var conversionTo = Normalize(conversion.ToUnit);
                    string? nextUnit = null;
                    ConversionDirection direction = ConversionDirection.Forward;

                    if (current.Equals(conversionFrom, StringComparison.OrdinalIgnoreCase))
                    {
                        nextUnit = conversionTo;
                        direction = ConversionDirection.Forward;
                    }
                    else if (current.Equals(conversionTo, StringComparison.OrdinalIgnoreCase))
                    {
                        nextUnit = conversionFrom;
                        direction = ConversionDirection.Reverse;
                    }

                    if (nextUnit != null &&
                        !visited.ContainsKey(nextUnit))
                    {
                        visited[nextUnit] = new ConversionPathStep(conversion, direction);
                        parent[nextUnit] = new ConversionPathStep(conversion, direction);
                        queue.Enqueue(nextUnit);
                    }
                }
            }

            return null;
        }

        private static string Normalize(string value)
        {
            return value?.Trim().ToLowerInvariant() ?? string.Empty;
        }

        private enum ConversionDirection
        {
            Forward,
            Reverse
        }

        private sealed record ConversionPathStep(UnitConversionEntity Conversion, ConversionDirection Direction);
    }
}
