using System;
using System.Collections.Generic;

namespace Coffee_Shop_Management_System.Models.CoffeeShop;

public partial class PriceChange
{
    public int PriceChangeId { get; set; }

    public int RawItemId { get; set; }

    public int? SupplierId { get; set; }

    public int? ReviewedByUserId { get; set; }

    public decimal OldUnitCost { get; set; }

    public decimal NewUnitCost { get; set; }

    public decimal? ChangePercent { get; set; }

    public string Status { get; set; } = null!;

    public DateTime RecordedAt { get; set; }

    public virtual RawItem RawItem { get; set; } = null!;

    public virtual Supplier? Supplier { get; set; }
}
