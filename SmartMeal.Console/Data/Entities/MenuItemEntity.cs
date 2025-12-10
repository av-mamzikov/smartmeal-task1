using System.Collections.Generic;

namespace SmartMeal.Console.Data.Entities;

public class MenuItemEntity
{
    public string Id { get; set; } = null!;

    public string Article { get; set; } = null!;

    public string Name { get; set; } = null!;

    public decimal Price { get; set; }

    public bool IsWeighted { get; set; }

    public string FullPath { get; set; } = null!;

    public ICollection<MenuItemBarcodeEntity> Barcodes { get; set; } = new List<MenuItemBarcodeEntity>();
}
