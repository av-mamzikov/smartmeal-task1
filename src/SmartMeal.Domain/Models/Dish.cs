namespace SmartMeal.Domain.Models;

public sealed class Dish
{
    private readonly IReadOnlyList<string> _barcodes;

    public Dish(
        string id,
        string article,
        string name,
        decimal price,
        bool isWeighted,
        string fullPath,
        IEnumerable<string>? barcodes = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Dish id is required", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(article))
        {
            throw new ArgumentException("Article is required", nameof(article));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required", nameof(name));
        }

        Id = id;
        Article = article;
        Name = name;
        Price = price;
        IsWeighted = isWeighted;
        FullPath = fullPath ?? string.Empty;
        _barcodes = (barcodes ?? Array.Empty<string>()).Select(b => b ?? string.Empty).ToArray();
    }

    public string Id { get; }

    public string Article { get; }

    public string Name { get; }

    public decimal Price { get; }

    public bool IsWeighted { get; }

    public string FullPath { get; }

    public IReadOnlyList<string> Barcodes => _barcodes;
}
