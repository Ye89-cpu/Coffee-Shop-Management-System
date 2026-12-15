using System;
using System.Collections.Generic;
using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Models.CoffeeShop;
using Coffee_Shop_Management_System.Features.Inventory.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Coffee_Shop_Management_System.Services
{
    public class InventoryService
    {
        private readonly CoffeeShopDbContext _context;
        public InventoryService(CoffeeShopDbContext context)
        {
            _context = context;
        }
        public IEnumerable<StockBalanceResult> GetAll()
        {
            IList<Inventory> inventories = _context.Inventories
                .Include(i => i.RawItem)
                .ToList();

            IList<StockBalanceResult> results = inventories
                .Select(i => new StockBalanceResult
                {
                    RawItemId = i.RawItemId,
                    RawItemName = i.RawItem.Name,
                    QuantityOnHand = i.QuantityOnHand,
                    ReservedQuantity = 0,
                    AvailableQuantity = i.QuantityOnHand
                })
                .ToList();

            return results;
        }
        public bool StockIn(StockMovementRequest request)
        {
            if (request.Quantity <= 0)
            {
                return false;
            }

            Inventory? inventory = _context.Inventories
                .FirstOrDefault(i => i.RawItemId == request.RawItemId);

            if (inventory == null)
            {
                inventory = new Inventory
                {
                    RawItemId = request.RawItemId,
                    QuantityOnHand = 0,
                    UpdatedAt = DateTime.Now
                };

                _context.Inventories.Add(inventory);
            }

            decimal beforeQuantity = inventory.QuantityOnHand;

            inventory.QuantityOnHand += request.Quantity;
            inventory.UpdatedAt = DateTime.Now;

            InventoryTransaction transaction = new InventoryTransaction
            {
                RawItemId = request.RawItemId,
                SupplierDeliveryItemId = request.SupplierDeliveryItemId,
                OrderId = request.OrderId,
                OrderItemId = request.OrderItemId,
                RefundId = request.RefundId,
                UserId = request.UserId,
                TransactionType = "Stock In",
                QuantityChange = request.Quantity,
                TotalQuantityBefore = beforeQuantity,
                TotalQuantityAfter = inventory.QuantityOnHand,
                UnitCost = request.UnitCost,
                Notes = request.Notes,
                CreatedAt = DateTime.Now
            };

            _context.InventoryTransactions.Add(transaction);

            return _context.SaveChanges() > 0;
        }

        public bool StockOut(StockMovementRequest request)
        {
            if (request.Quantity <= 0)
            {
                return false;
            }

            Inventory? inventory = _context.Inventories
                .FirstOrDefault(i => i.RawItemId == request.RawItemId);

            if (inventory == null ||
                inventory.QuantityOnHand < request.Quantity)
            {
                return false;
            }

            decimal beforeQuantity = inventory.QuantityOnHand;

            inventory.QuantityOnHand -= request.Quantity;
            inventory.UpdatedAt = DateTime.Now;

            InventoryTransaction transaction = new InventoryTransaction
            {
                RawItemId = request.RawItemId,
                OrderId = request.OrderId,
                OrderItemId = request.OrderItemId,
                RefundId = request.RefundId,
                UserId = request.UserId,
                TransactionType = "Stock Out",
                QuantityChange = -request.Quantity,
                TotalQuantityBefore = beforeQuantity,
                TotalQuantityAfter = inventory.QuantityOnHand,
                Notes = request.Notes,
                CreatedAt = DateTime.Now
            };

            _context.InventoryTransactions.Add(transaction);

            return _context.SaveChanges() > 0;
        }
    }
}
