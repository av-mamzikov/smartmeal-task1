namespace SmartMeal.Domain.Models;

public sealed class Order
{
    private readonly IReadOnlyCollection<OrderItem> _items;

    public Order(string id, IEnumerable<OrderItem> items)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Order id is required", nameof(id));
        }

        if (items is null)
        {
            throw new ArgumentNullException(nameof(items));
        }

        var orderItems = items.ToArray();
        if (orderItems.Length == 0)
        {
            throw new ArgumentException("Order must contain at least one item.", nameof(items));
        }

        Id = id;
        _items = orderItems;
    }

    public Order(Guid id, IEnumerable<OrderItem> items)
        : this(id.ToString(), items)
    {
    }

    public string Id { get; }

    public IReadOnlyCollection<OrderItem> Items => _items;
}
