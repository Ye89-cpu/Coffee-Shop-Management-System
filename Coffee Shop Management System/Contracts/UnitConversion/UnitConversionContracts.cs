using System.ComponentModel.DataAnnotations;

namespace Coffee_Shop_Management_System.Features.UnitConversion.Contracts
{
    public class UnitConversionRequest
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int RawItemId { get; set; }

        [Required]
        [StringLength(30)]
        public string FromUnit { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string ToUnit { get; set; } = string.Empty;

        [Required]
        [Range(typeof(decimal), "0.000001", "79228162514264337593543950335")]
        public decimal Factor { get; set; }
    }

    public class UnitConversionResult
    {
        public int UnitConversionId { get; set; }
        public int RawItemId { get; set; }
        public string RawItemName { get; set; } = string.Empty;
        public string FromUnit { get; set; } = string.Empty;
        public string ToUnit { get; set; } = string.Empty;
        public decimal Factor { get; set; }
    }

    public class RawItemUnitOption
    {
        public int RawItemId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string BaseUnit { get; set; } = string.Empty;
    }

    public class ConversionRequest
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int RawItemId { get; set; }

        [Required]
        [Range(typeof(decimal), "0", "79228162514264337593543950335")]
        public decimal Value { get; set; }

        [Required]
        [StringLength(30)]
        public string FromUnit { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string ToUnit { get; set; } = string.Empty;
    }

    public class ConversionResult
    {
        public bool Success { get; set; }
        public decimal ConvertedValue { get; set; }
        public decimal OverallFactor { get; set; }
        public string FromUnit { get; set; } = string.Empty;
        public string ToUnit { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;

        public static ConversionResult Successful(decimal value, string fromUnit, string toUnit,
            decimal factor, string message = "")
        {
            return new ConversionResult
            {
                Success = true,
                ConvertedValue = value,
                OverallFactor = factor,
                FromUnit = fromUnit,
                ToUnit = toUnit,
                Message = message
            };
        }

        public static ConversionResult Failed(string message)
        {
            return new ConversionResult
            {
                Success = false,
                Message = message
            };
        }
    }

    public class UnitConversionCreateResult
    {
        public bool Success { get; set; }
        public int UnitConversionId { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;

        public static UnitConversionCreateResult Successful(int id)
        {
            return new UnitConversionCreateResult
            {
                Success = true,
                UnitConversionId = id
            };
        }

        public static UnitConversionCreateResult Failed(string errorMessage)
        {
            return new UnitConversionCreateResult
            {
                Success = false,
                ErrorMessage = errorMessage
            };
        }
    }
}
