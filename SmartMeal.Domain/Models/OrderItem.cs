namespace SmartMeal.Domain.Models;

public sealed class OrderItem
{
    public OrderItem(string dishId, decimal quantity)
    {
        if (string.IsNullOrWhiteSpace(dishId))
        {
            throw new ArgumentException("Dish id is required", nameof(dishId));
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Quantity must be greater than zero.");
        }

        DishId = dishId;
        Quantity = quantity;
    }

    public string DishId { get; }

    public decimal Quantity { get; }
}
