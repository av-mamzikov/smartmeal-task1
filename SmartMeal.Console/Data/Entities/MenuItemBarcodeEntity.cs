namespace SmartMeal.Console.Data.Entities;

public class MenuItemBarcodeEntity
{
    public int Id { get; set; }

    public string Value { get; set; } = null!;

    public string MenuItemId { get; set; } = null!;

    public MenuItemEntity MenuItem { get; set; } = null!;
}
