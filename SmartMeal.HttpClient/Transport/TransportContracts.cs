namespace SmartMeal.HttpClient.Transport;

internal static class SmartMealCommands
{
    public const string GetMenu = "GetMenu";
    public const string SendOrder = "SendOrder";
}

internal sealed record CommandRequest<TParameters>(string Command, TParameters CommandParameters);

internal sealed record GetMenuCommandParameters(bool WithPrice);

internal sealed record SendOrderCommandParameters(string OrderId, IReadOnlyCollection<SendOrderMenuItemDto> MenuItems);

internal sealed record SendOrderMenuItemDto(string Id, string Quantity);

internal sealed class CommandResponse<TData>
{
    public string Command { get; set; } = string.Empty;

    public bool Success { get; set; }

    public string? ErrorMessage { get; set; }

    public TData? Data { get; set; }
}

internal sealed class MenuItemsResponseData
{
    public List<MenuItemDto> MenuItems { get; set; } = new();
}

internal sealed class MenuItemDto
{
    public string Id { get; set; } = string.Empty;

    public string Article { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public bool IsWeighted { get; set; }

    public string FullPath { get; set; } = string.Empty;

    public List<string> Barcodes { get; set; } = new();
}
