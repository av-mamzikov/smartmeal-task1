using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartMeal.Console.Data;
using SmartMeal.Console.Data.Entities;
using SmartMeal.Domain.Contracts;
using SmartMeal.Domain.Models;

namespace SmartMeal.Console.Services;

internal sealed class ConsoleWorkflow
{
    private readonly IMenuOrderingClient _menuClient;
    private readonly SmartMealDbContext _dbContext;
    private readonly ILogger<ConsoleWorkflow> _logger;

    public ConsoleWorkflow(
        IMenuOrderingClient menuClient,
        SmartMealDbContext dbContext,
        ILogger<ConsoleWorkflow> logger)
    {
        _menuClient = menuClient;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting application workflow");

        var menuResult = await _menuClient.GetMenuAsync(withPrice: true, cancellationToken);
        if (!menuResult.IsSuccess)
        {
            var error = menuResult.ErrorMessage ?? "Не удалось получить меню.";
            _logger.LogError("Menu request failed: {Error}", error);
            System.Console.WriteLine(error);
            return;
        }

        var dishes = menuResult.Value ?? Array.Empty<Dish>();
        await PersistMenuAsync(dishes, cancellationToken);
        PrintMenu(dishes);

        var order = await PromptForOrderAsync(cancellationToken);
        if (order is null)
        {
            _logger.LogInformation("Order entry cancelled by user");
            System.Console.WriteLine("Ввод отменён. Работа завершена.");
            return;
        }

        var sendResult = await _menuClient.SendOrderAsync(order, cancellationToken);
        if (!sendResult.IsSuccess)
        {
            var error = sendResult.ErrorMessage ?? "Ошибка отправки заказа.";
            _logger.LogError("Order send failed: {Error}", error);
            System.Console.WriteLine(error);
            return;
        }

        _logger.LogInformation("Order {OrderId} sent successfully", order.Id);
        System.Console.WriteLine("УСПЕХ");
    }

    private async Task PersistMenuAsync(IReadOnlyCollection<Dish> dishes, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Persisting {Count} menu items to database", dishes.Count);

        // Clean existing data to avoid stale entries.
        _dbContext.MenuItemBarcodes.RemoveRange(_dbContext.MenuItemBarcodes);
        _dbContext.MenuItems.RemoveRange(_dbContext.MenuItems);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var entities = dishes.Select(dish => new MenuItemEntity
        {
            Id = dish.Id,
            Article = dish.Article,
            Name = dish.Name,
            Price = dish.Price,
            IsWeighted = dish.IsWeighted,
            FullPath = dish.FullPath,
            Barcodes = dish.Barcodes.Select(barcode => new MenuItemBarcodeEntity
            {
                Value = barcode,
            }).ToList()
        }).ToList();

        await _dbContext.MenuItems.AddRangeAsync(entities, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void PrintMenu(IEnumerable<Dish> dishes)
    {
        System.Console.WriteLine("Меню:");
        System.Console.WriteLine("Название – Код (артикул) – Цена за единицу");

        foreach (var dish in dishes)
        {
            System.Console.WriteLine(
                $"{dish.Name} – {dish.Article} – {dish.Price.ToString("0.##", CultureInfo.InvariantCulture)}");
        }
    }

    private async Task<Order?> PromptForOrderAsync(CancellationToken cancellationToken)
    {
        var menuItems = await _dbContext.MenuItems
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Article, cancellationToken);

        if (menuItems.Count == 0)
        {
            System.Console.WriteLine("В базе нет блюд, заказ оформить невозможно.");
            return null;
        }

        while (true)
        {
            System.Console.WriteLine();
            System.Console.WriteLine("Введите заказ в формате Код:Количество;... или оставьте пустую строку для отмены:");
            var input = System.Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            if (TryParseOrder(input, menuItems, out var items, out var errorMessage))
            {
                var orderId = Guid.NewGuid();
                return new Order(orderId, items);
            }

            System.Console.WriteLine(errorMessage);
        }
    }

    private static bool TryParseOrder(
        string input,
        IReadOnlyDictionary<string, MenuItemEntity> menuItems,
        out List<OrderItem> orderItems,
        out string errorMessage)
    {
        orderItems = new List<OrderItem>();
        errorMessage = string.Empty;

        var pairs = input.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (pairs.Length == 0)
        {
            errorMessage = "Строка заказа пустая.";
            return false;
        }

        foreach (var pair in pairs)
        {
            var parts = pair.Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length != 2)
            {
                errorMessage = $"Некорректный формат пары '{pair}'.";
                orderItems.Clear();
                return false;
            }

            var article = parts[0];
            var quantityToken = NormalizeQuantityToken(parts[1]);

            if (!menuItems.TryGetValue(article, out var menuItem))
            {
                errorMessage = $"Блюдо с кодом '{article}' не найдено.";
                orderItems.Clear();
                return false;
            }

            if (!decimal.TryParse(quantityToken, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var quantity) || quantity <= 0)
            {
                errorMessage = $"Некорректное количество '{parts[1]}' для кода '{article}'.";
                orderItems.Clear();
                return false;
            }

            orderItems.Add(new OrderItem(menuItem.Id, quantity));
        }

        return true;
    }

    private static string NormalizeQuantityToken(string value)
    {
        return value.Replace(',', '.');
    }
}
