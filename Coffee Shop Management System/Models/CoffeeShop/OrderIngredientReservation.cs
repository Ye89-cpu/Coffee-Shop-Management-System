using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Coffee_Shop_Management_System.Models.CoffeeShop;

public partial class OrderIngredientReservation
{
    [Key]
    public int ReservationId { get; set; }

    public int OrderItemId { get; set; }

    public int RawItemId { get; set; }

    public int SupplierDeliveryItemId { get; set; }

    public decimal QuantityReserved { get; set; }

    public string Status { get; set; } = null!;

    public DateTime ReservedAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? ConsumedAt { get; set; }

    public DateTime? ReleasedAt { get; set; }

    public virtual OrderItem OrderItem { get; set; } = null!;

    public virtual RawItem RawItem { get; set; } = null!;

    public virtual SupplierDeliveryItem SupplierDeliveryItem { get; set; } = null!;
}