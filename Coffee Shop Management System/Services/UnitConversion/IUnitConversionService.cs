using Coffee_Shop_Management_System.Features.UnitConversion.Contracts;

namespace Coffee_Shop_Management_System.Services.UnitConversion
{
    public interface IUnitConversionService
    {
        Task<IReadOnlyList<UnitConversionResult>> GetAllAsync();
        Task<UnitConversionResult?> GetByIdAsync(int id);
        Task<IReadOnlyList<RawItemUnitOption>> GetRawItemsAsync();
        Task<UnitConversionCreateResult> CreateAsync(UnitConversionRequest request);
        Task<UnitConversionCreateResult> UpdateAsync(int id, UnitConversionRequest request);
        Task<bool> DeleteAsync(int id);
        Task<ConversionResult> ConvertAsync(ConversionRequest request);

        decimal ConvertUnits(decimal value, Unit fromUnit, Unit toUnit);
        bool IsAmountValid(decimal neededAmount, decimal quantityOnHand);

        public enum Unit
        {
            Gram,
            Milligram,
            Liter,
            Milliliter
        }
    }
}
