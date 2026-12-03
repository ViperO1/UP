using System;
using System.Collections.Generic;

namespace UP02.Models;

public partial class Product
{
    public int Id { get; set; }

    public string Article { get; set; } = null!;

    public string Name { get; set; } = null!;

    public int UnitId { get; set; }

    public decimal Price { get; set; }

    public int SupplierId { get; set; }

    public int PublisherId { get; set; }

    public int CategoryId { get; set; }

    public int Discount { get; set; }

    public int StockQuantity { get; set; }

    public string? Description { get; set; }

    public string? Image { get; set; }

    public virtual Category Category { get; set; } = null!;

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual Publisher Publisher { get; set; } = null!;

    public virtual Supplier Supplier { get; set; } = null!;

    public virtual Unit Unit { get; set; } = null!;
}
