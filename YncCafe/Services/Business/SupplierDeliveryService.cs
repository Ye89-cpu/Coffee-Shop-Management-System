using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

using System.Globalization;
using System.Data;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels;

using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class SupplierDeliveryService
    {

        private readonly CoffeeShopBusinessDbContext _context;

        private readonly PriceChangeService _priceChangeService;

        public SupplierDeliveryService(
            CoffeeShopBusinessDbContext context,
            PriceChangeService priceChangeService)
        {
            _context = context;
            _priceChangeService = priceChangeService;
        }

        public async Task<List<SupplierDeliveryItemInputViewModel>>
            ImportItemsFromExcelAsync(
                IFormFile file,
                CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
                throw new InvalidOperationException(
                    "Please select a non-empty Excel file.");

            if (!string.Equals(
                    Path.GetExtension(file.FileName),
                    ".xlsx",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Upload an Excel workbook in .xlsx format.");
            }

            if (file.Length > 5 * 1024 * 1024)
                throw new InvalidOperationException(
                    "The Excel file must be 5 MB or smaller.");

            await using var stream = file.OpenReadStream();
            using var workbook = OpenWorkbook(stream);

            var sheet = workbook.NumberOfSheets > 0
                ? workbook.GetSheetAt(0)
                : null;

            if (sheet == null || sheet.GetRow(0) == null)
                throw new InvalidOperationException(
                    "The Excel file must contain a header row.");

            var headerRow = sheet.GetRow(0);
            var headers = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);

            for (int column = 0; column < headerRow.LastCellNum; column++)
            {
                string header = headerRow.GetCell(column)
                    ?.ToString()?.Trim() ?? string.Empty;

                if (!string.IsNullOrEmpty(header))
                {
                    if (headers.ContainsKey(header))
                        throw new InvalidOperationException(
                            $"Excel format is invalid. The '{header}' column appears more than once.");

                    headers[header] = column;
                }
            }

            string[] requiredHeaders =
            {
                "Raw Item",
                "Batch Number",
                "Quantity",
                "Unit Cost",
                "Expiry Date"
            };

            var missingHeaders = requiredHeaders
                .Where(header => !headers.ContainsKey(header))
                .ToList();

            if (missingHeaders.Count > 0)
            {
                throw new InvalidOperationException(
                    "Excel format is invalid. Required columns: "
                    + string.Join(", ", requiredHeaders) + ".");
            }

            var rawItems = await _context.RawItems
                .Where(item => item.IsActive)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var importedItems =
                new List<SupplierDeliveryItemInputViewModel>();
            var errors = new List<string>();
            var formatter = new DataFormatter(CultureInfo.InvariantCulture);

            for (int rowIndex = 1; rowIndex <= sheet.LastRowNum; rowIndex++)
            {
                var row = sheet.GetRow(rowIndex);

                if (row == null || Enumerable.Range(0, requiredHeaders.Length)
                    .All(column => string.IsNullOrWhiteSpace(
                        GetCellText(row, headers[requiredHeaders[column]], formatter))))
                {
                    continue;
                }

                int excelRowNumber = rowIndex + 1;
                string rawItemName = GetCellText(
                    row, headers["Raw Item"], formatter);
                string batchNumber = GetCellText(
                    row, headers["Batch Number"], formatter);
                string expiryText = GetCellText(
                    row, headers["Expiry Date"], formatter);

                var rawItemMatches = rawItems
                    .Where(item =>
                        string.Equals(
                            item.Name.Trim(),
                            rawItemName,
                            StringComparison.OrdinalIgnoreCase)
                        || string.Equals(
                            $"{item.Name} ({item.BaseUnit})".Trim(),
                            rawItemName,
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (rawItemMatches.Count != 1)
                {
                    errors.Add(rawItemMatches.Count == 0
                        ? $"Row {excelRowNumber}: raw item '{rawItemName}' was not found or is inactive."
                        : $"Row {excelRowNumber}: raw item '{rawItemName}' is ambiguous; use its full name and unit.");
                    continue;
                }

                if (batchNumber.Length > 100)
                {
                    errors.Add(
                        $"Row {excelRowNumber}: batch number must be 100 characters or fewer.");
                    continue;
                }

                if (!TryReadDecimal(
                        row.GetCell(headers["Quantity"]),
                        formatter,
                        out decimal quantity)
                    || quantity <= 0
                    || decimal.Round(quantity, 3) != quantity)
                {
                    errors.Add(
                        $"Row {excelRowNumber}: quantity must be greater than zero and have at most 3 decimal places.");
                    continue;
                }

                if (!TryReadDecimal(
                        row.GetCell(headers["Unit Cost"]),
                        formatter,
                        out decimal unitCost)
                    || unitCost < 0
                    || decimal.Round(unitCost, 2) != unitCost)
                {
                    errors.Add(
                        $"Row {excelRowNumber}: unit cost must be zero or greater and have at most 2 decimal places.");
                    continue;
                }

                DateTime? expiryDate = null;
                if (!string.IsNullOrWhiteSpace(expiryText))
                {
                    var expiryCell = row.GetCell(headers["Expiry Date"]);
                    if (expiryCell != null
                        && expiryCell.CellType == CellType.Numeric
                        && DateUtil.IsValidExcelDate(
                            expiryCell.NumericCellValue))
                    {
                        expiryDate = DateUtil.GetJavaDate(
                            expiryCell.NumericCellValue).Date;
                    }
                    else if (DateTime.TryParse(
                        expiryText,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime parsedExpiryDate))
                    {
                        expiryDate = parsedExpiryDate.Date;
                    }
                    else
                    {
                        errors.Add(
                            $"Row {excelRowNumber}: expiry date must be a valid Excel date or YYYY-MM-DD.");
                        continue;
                    }
                }

                importedItems.Add(new SupplierDeliveryItemInputViewModel
                {
                    RawItemId = rawItemMatches[0].RawItemId,
                    BatchNumber = string.IsNullOrWhiteSpace(batchNumber)
                        ? null
                        : batchNumber,
                    QuantityReceived = quantity,
                    UnitCost = unitCost,
                    ExpiryDate = expiryDate
                });
            }

            if (errors.Count > 0)
                throw new InvalidOperationException(
                    string.Join(Environment.NewLine, errors));

            if (importedItems.Count == 0)
                throw new InvalidOperationException(
                    "The Excel file contains no delivery rows.");

            return importedItems;
        }

        public byte[] CreateExcelTemplate()
        {
            using var workbook = new XSSFWorkbook();
            var sheet = workbook.CreateSheet("Supplier Delivery");
            var headerRow = sheet.CreateRow(0);
            string[] headers =
            {
                "Raw Item",
                "Batch Number",
                "Quantity",
                "Unit Cost",
                "Expiry Date"
            };

            for (int column = 0; column < headers.Length; column++)
            {
                headerRow.CreateCell(column).SetCellValue(headers[column]);
                sheet.SetColumnWidth(column, 20 * 256);
            }

            sheet.CreateFreezePane(0, 1);

            using var stream = new MemoryStream();
            workbook.Write(stream);
            return stream.ToArray();
        }

        private static string GetCellText(
            IRow row,
            int column,
            DataFormatter formatter)
        {
            var cell = row.GetCell(column);
            return cell == null
                ? string.Empty
                : formatter.FormatCellValue(cell).Trim();
        }

        private static XSSFWorkbook OpenWorkbook(Stream stream)
        {
            try
            {
                return new XSSFWorkbook(stream);
            }
            catch (NPOI.Openxml4Net.Exceptions.NotOfficeXmlFileException)
            {
                throw new InvalidOperationException(
                    "The selected file is not a valid .xlsx workbook.");
            }
            catch (NPOI.POIXMLException)
            {
                throw new InvalidOperationException(
                    "The selected file is not a valid .xlsx workbook.");
            }
            catch (IOException)
            {
                throw new InvalidOperationException(
                    "The selected file could not be read as an Excel workbook.");
            }
        }

        private static bool TryReadDecimal(
            ICell? cell,
            DataFormatter formatter,
            out decimal value)
        {
            if (cell?.CellType == CellType.Numeric)
            {
                try
                {
                    value = Convert.ToDecimal(cell.NumericCellValue);
                    return true;
                }
                catch (OverflowException)
                {
                    value = 0;
                    return false;
                }
            }

            return decimal.TryParse(
                cell == null ? string.Empty : formatter.FormatCellValue(cell),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out value);
        }

        public async Task<int> CreateAsync(
            SupplierDeliveryCreateViewModel model,
            int userId,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0)
                throw new InvalidOperationException(
                    "Invalid user account.");

            if (model.Items == null || model.Items.Count == 0)
                throw new InvalidOperationException(
                    "Please add at least one raw item.");

            if (model.Items.Any(x =>
                x.RawItemId <= 0 ||
                x.QuantityReceived <= 0 ||
                x.UnitCost < 0))
            {
                throw new InvalidOperationException(
                    "Invalid raw item information.");
            }

            if (model.Items.Any(x =>
                x.ExpiryDate.HasValue &&
                x.ExpiryDate.Value.Date < model.DeliveredAt.Date))
            {
                throw new InvalidOperationException(
                    "Expiry date cannot be earlier than delivery date.");
            }

            // Start SQL transaction
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken
                );

            // Check supplier
            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(
                    x => x.SupplierId == model.SupplierId
                         && x.IsActive,
                    cancellationToken
                );

            if (supplier == null)
                throw new InvalidOperationException(
                    "Supplier not found or inactive.");

            // Load all active raw items
            var rawItemIds = model.Items
                .Select(x => x.RawItemId)
                .Distinct()
                .ToList();

            var rawItems = await _context.RawItems
                .Where(x =>
                    rawItemIds.Contains(x.RawItemId)
                    && x.IsActive)
                .ToDictionaryAsync(
                    x => x.RawItemId,
                    cancellationToken
                );

            if (rawItems.Count != rawItemIds.Count)
                throw new InvalidOperationException(
                    "One or more raw items are unavailable.");

            // Create delivery header
            var delivery = new SupplierDelivery
            {
                SupplierId = model.SupplierId,

                RecordedByUserId = userId,

                DeliveredByName =
                    model.DeliveredByName.Trim(),

                DeliveredAt = model.DeliveredAt,

                Notes = string.IsNullOrWhiteSpace(model.Notes)
                    ? null
                    : model.Notes.Trim()
            };

            _context.SupplierDeliveries.Add(delivery);

            // Keep one Inventory object per RawItem
            var inventoryMap = new Dictionary<int, Inventory>();

            var pendingTransactions =
                new List<PendingInventoryRecord>();

            // Process each delivered batch
            foreach (var input in model.Items)
            {
                var rawItem = rawItems[input.RawItemId];

                // Validate SQL decimal precision
                if (decimal.Round(input.QuantityReceived, 3)
                    != input.QuantityReceived)
                {
                    throw new InvalidOperationException(
                        "Quantity allows only 3 decimal places.");
                }

                if (decimal.Round(input.UnitCost, 2)
                    != input.UnitCost)
                {
                    throw new InvalidOperationException(
                        "Unit cost allows only 2 decimal places.");
                }

                // Detect purchase price changes
                await _priceChangeService.DetectPriceChangeAsync(
                    rawItem,
                    model.SupplierId,
                    input.UnitCost,
                    cancellationToken
                );


                if (!inventoryMap.TryGetValue(
                    input.RawItemId,
                    out var inventory))
                {
                    inventory = await _context.Inventories
                        .FirstOrDefaultAsync(
                            x => x.RawItemId == input.RawItemId,
                            cancellationToken
                        );

                    if (inventory == null)
                    {
                        inventory = new Inventory
                        {
                            RawItemId = input.RawItemId,
                            QuantityOnHand = 0m,
                            UpdatedAt = DateTime.Now
                        };

                        _context.Inventories.Add(inventory);
                    }

                    inventoryMap.Add(
                        input.RawItemId,
                        inventory
                    );
                }

                // Calculate total stock
                decimal totalBefore =
                    inventory.QuantityOnHand;

                decimal totalAfter =
                    totalBefore + input.QuantityReceived;

                inventory.QuantityOnHand = totalAfter;
                inventory.UpdatedAt = DateTime.Now;

                // Create batch
                var batch = new SupplierDeliveryItem
                {
                    RawItemId = input.RawItemId,

                    BatchNumber =
                        string.IsNullOrWhiteSpace(input.BatchNumber)
                        ? null
                        : input.BatchNumber.Trim(),

                    QuantityReceived = input.QuantityReceived,

                    QuantityRemaining = input.QuantityReceived,

                    UnitCost = input.UnitCost,

                    ExpiryDate = input.ExpiryDate.HasValue
                        ? DateOnly.FromDateTime(
                            input.ExpiryDate.Value.Date)
                        : null
                };

                delivery.SupplierDeliveryItems.Add(batch);

                pendingTransactions.Add(
                    new PendingInventoryRecord
                    {
                        Batch = batch,
                        RawItemId = input.RawItemId,
                        Quantity = input.QuantityReceived,
                        TotalBefore = totalBefore,
                        TotalAfter = totalAfter,
                        UnitCost = input.UnitCost,
                        BatchNumber = batch.BatchNumber
                    }
                );
            }

            // Save delivery, batches and inventory
            await _context.SaveChangesAsync(cancellationToken);

            // Create stock transaction records
            foreach (var record in pendingTransactions)
            {
                var stockTransaction = new InventoryTransaction
                {
                    RawItemId = record.RawItemId,

                    SupplierDeliveryItemId =
                        record.Batch.SupplierDeliveryItemId,

                    UserId = userId,

                    TransactionType = "StockReceived",

                    QuantityChange = record.Quantity,

                    TotalQuantityBefore = record.TotalBefore,

                    TotalQuantityAfter = record.TotalAfter,

                    BatchQuantityBefore = 0m,

                    BatchQuantityAfter = record.Quantity,

                    UnitCost = record.UnitCost,

                    Notes = $"Supplier Delivery #{delivery.SupplierDeliveryId}"
                        + (string.IsNullOrWhiteSpace(record.BatchNumber)
                            ? ""
                            : $" | Batch: {record.BatchNumber}"),

                    CreatedAt = DateTime.Now
                };

                _context.InventoryTransactions.Add(
                    stockTransaction
                );
            }

            await _context.SaveChangesAsync(cancellationToken);

            // Commit everything together
            await transaction.CommitAsync(cancellationToken);

            return delivery.SupplierDeliveryId;
        }

        private class PendingInventoryRecord
        {
            public SupplierDeliveryItem Batch { get; set; } = null!;

            public int RawItemId { get; set; }

            public decimal Quantity { get; set; }

            public decimal TotalBefore { get; set; }

            public decimal TotalAfter { get; set; }

            public decimal UnitCost { get; set; }

            public string? BatchNumber { get; set; }
        }
    }
}
