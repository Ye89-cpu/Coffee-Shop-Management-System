using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business
{
    public class ProductionBatch
    {
        public int ProductionBatchId { get; set; }

        // Prevent duplicate production submissions
        public Guid ClientRequestId { get; set; }

        public string BatchNumber { get; set; } = null!;

        public int ProductionRecipeId { get; set; }

        public int OutputRawItemId { get; set; }

        // Number of recipe batches
        public int BatchCount { get; set; }

        // Recipe yield at production time
        public decimal YieldPerBatch { get; set; }

        // Expected finished quantity
        public decimal ExpectedQuantity { get; set; }

        // Actual finished quantity
        public decimal ActualQuantity { get; set; }

        // Estimated ingredient cost
        public decimal EstimatedTotalCost { get; set; }

        // Actual consumed ingredient cost
        public decimal ActualTotalCost { get; set; }

        // Actual cost per finished unit
        public decimal UnitCost { get; set; }

        public DateTime ProducedAt { get; set; }

        public int ProducedByUserId { get; set; }

        public string Status { get; set; } = "Completed";

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; }

        // Navigation properties

        public virtual ProductionRecipe ProductionRecipe
        { get; set; } = null!;

        public virtual RawItem OutputRawItem
        { get; set; } = null!;

        public virtual ICollection<ProductionBatchItem>
            ProductionBatchItems
        { get; set; }
            = new List<ProductionBatchItem>();

        public virtual FinishedProductBatch?
            FinishedProductBatch
        { get; set; }
    }
}