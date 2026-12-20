using System;
using System.Collections.Generic;
namespace CoffeeShopTestDb.Models.Business
{
    public class FinishedProductBatch
    {
        public int FinishedProductBatchId { get; set; }

        public int ProductionBatchId { get; set; }

        public int RawItemId { get; set; }

        // Original finished quantity
        public decimal QuantityProduced { get; set; }

        // Remaining physical stock
        public decimal QuantityRemaining { get; set; }

        // Actual cost per finished unit
        public decimal UnitCost { get; set; }

        public DateOnly ExpiryDate { get; set; }

        public DateTime CreatedAt { get; set; }

        // Navigation properties

        public virtual ProductionBatch ProductionBatch
        { get; set; } = null!;

        public virtual RawItem RawItem
        { get; set; } = null!;
        public virtual ICollection<OrderIngredientReservation>
        OrderIngredientReservations
            { get; set; }
        = new List<OrderIngredientReservation>();
    }
}