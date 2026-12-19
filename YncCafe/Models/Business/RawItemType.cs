using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class RawItemType
{
    public int RawItemTypeId { get; set; }

    public int CreatedByUserId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<RawItem> RawItems { get; set; } = new List<RawItem>();
}
