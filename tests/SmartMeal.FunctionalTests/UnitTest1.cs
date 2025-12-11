using System.IO;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SmartMeal.Console.Data;
using SmartMeal.Console.Data.Entities;
using SmartMeal.Console.Services;
using SmartMeal.Domain.Contracts;
using SmartMeal.FunctionalTests.Infrastructure;
using SmartMeal.HttpClient.Configuration;
using SmartMeal.HttpClient.Services;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SmartMeal.FunctionalTests;

public sealed class ConsoleWorkflowTests
{
    private const string Username = "functional-user";
    private const string Password = "functional-pass";

    [Fact]
    public async Task RunAsync_MenuAndOrderSuccess_WritesSuccessAndPersistsMenu()
    {
        FakeSmartMealRequest? capturedOrderRequest = null;

        var handlerFactory = () => new FakeSmartMealApiHandler(
            Username,
            Password,
            new Dictionary<string, Func<FakeSmartMealRequest, FakeSmartMealResponse>>(StringComparer.Ordinal)
            {
                ["GetMenu"] = _ => FakeSmartMealResponseFactory.Success("GetMenu", new
                {
                    MenuItems = new[]
                    {
                        CreateMenuItem("5979224", "A1004292", "Каша гречневая", 50m, false, "ПРОИЗВОДСТВО\\Гарниры", new []{ "57890975627974236429" }),
                        CreateMenuItem("9084246", "A1004293", "Конфеты Коровка", 300m, true, "ДЕСЕРТЫ\\Развес", Array.Empty<string>())
                    }
                }),
                ["SendOrder"] = request =>
                {
                    capturedOrderRequest = request;
                    return FakeSmartMealResponseFactory.Success("SendOrder");
                }
            });

        var result = await RunWorkflowAsync(handlerFactory, "A1004292:1");

        Assert.Contains("УСПЕХ", result.ConsoleOutput, StringComparison.Ordinal);
        Assert.Collection(
            result.MenuItems,
            first =>
            {
                Assert.Equal("A1004292", first.Article);
                Assert.Equal(1, first.Barcodes.Count);
            },
            second =>
            {
                Assert.Equal("A1004293", second.Article);
            });

        Assert.NotNull(capturedOrderRequest);
        Assert.Equal("SendOrder", capturedOrderRequest!.Command);

        var commandParameters = capturedOrderRequest.Body.GetProperty("CommandParameters");
        var menuItems = commandParameters.GetProperty("MenuItems");
        Assert.Equal(1, menuItems.GetArrayLength());
        Assert.Equal("5979224", menuItems[0].GetProperty("Id").GetString());
        Assert.Equal("1", menuItems[0].GetProperty("Quantity").GetString());
    }

    [Fact]
    public async Task RunAsync_MenuRequestFails_PrintsErrorAndStops()
    {
        var handlerFactory = () => new FakeSmartMealApiHandler(
            Username,
            Password,
            new Dictionary<string, Func<FakeSmartMealRequest, FakeSmartMealResponse>>(StringComparer.Ordinal)
            {
                ["GetMenu"] = _ => FakeSmartMealResponseFactory.Failure("GetMenu", "Сервер недоступен")
            });

        var result = await RunWorkflowAsync(handlerFactory);

        Assert.Contains("Сервер недоступен", result.ConsoleOutput, StringComparison.Ordinal);
        Assert.Empty(result.MenuItems);
    }

    [Fact]
    public async Task RunAsync_OrderSendFails_PrintsErrorMessage()
    {
        var handlerFactory = () => new FakeSmartMealApiHandler(
            Username,
            Password,
            new Dictionary<string, Func<FakeSmartMealRequest, FakeSmartMealResponse>>(StringComparer.Ordinal)
            {
                ["GetMenu"] = _ => FakeSmartMealResponseFactory.Success("GetMenu", new
                {
                    MenuItems = new[]
                    {
                        CreateMenuItem("5979224", "A1004292", "Каша гречневая", 50m, false, "ПРОИЗВОДСТВО\\Гарниры", new []{ "57890975627974236429" })
                    }
                }),
                ["SendOrder"] = _ => FakeSmartMealResponseFactory.Failure("SendOrder", "Ошибка отправки заказа.")
            });

        var result = await RunWorkflowAsync(handlerFactory, "A1004292:2");

        Assert.Contains("Ошибка отправки заказа.", result.ConsoleOutput, StringComparison.Ordinal);
        Assert.Single(result.MenuItems);
    }

    private static async Task<WorkflowRunResult> RunWorkflowAsync(Func<FakeSmartMealApiHandler> handlerFactory, string? orderInput = null)
    {
        using var serviceProvider = BuildServiceProvider(handlerFactory);
        using var scope = serviceProvider.CreateScope();

        var workflow = scope.ServiceProvider.GetRequiredService<ConsoleWorkflow>();
        var dbContext = scope.ServiceProvider.GetRequiredService<SmartMealDbContext>();

        using var consoleScope = new ConsoleRedirectionScope(orderInput);

        await workflow.RunAsync();

        var menuItems = await dbContext.MenuItems
            .Include(x => x.Barcodes)
            .AsNoTracking()
            .ToListAsync();

        return new WorkflowRunResult(consoleScope.ReadOutput(), menuItems);
    }

    private static ServiceProvider BuildServiceProvider(Func<FakeSmartMealApiHandler> handlerFactory)
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddProvider(NullLoggerProvider.Instance));

        services.AddDbContext<SmartMealDbContext>(options =>
        {
            options.UseInMemoryDatabase($"smartmeal-tests-{Guid.NewGuid()}");
        });

        services.Configure<SmartMealHttpClientOptions>(options =>
        {
            options.BaseUrl = "http://localhost/";
            options.Username = Username;
            options.Password = Password;
            options.Timeout = TimeSpan.FromSeconds(5);
        });

        services.AddHttpClient<SmartMealHttpClientService>((sp, client) =>
        {
            var httpOptions = sp.GetRequiredService<IOptions<SmartMealHttpClientOptions>>().Value;
            client.BaseAddress = new Uri(httpOptions.BaseUrl);
            client.Timeout = httpOptions.Timeout;
        }).ConfigurePrimaryHttpMessageHandler(handlerFactory);

        services.AddScoped<IMenuOrderingClient>(sp => sp.GetRequiredService<SmartMealHttpClientService>());
        services.AddScoped<ConsoleWorkflow>();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true
        });
    }

    private static object CreateMenuItem(
        string id,
        string article,
        string name,
        decimal price,
        bool isWeighted,
        string fullPath,
        IEnumerable<string> barcodes)
    {
        return new
        {
            Id = id,
            Article = article,
            Name = name,
            Price = price,
            IsWeighted = isWeighted,
            FullPath = fullPath,
            Barcodes = barcodes.ToArray()
        };
    }

    private sealed class ConsoleRedirectionScope : IDisposable
    {
        private readonly TextWriter _originalOut = global::System.Console.Out;
        private readonly TextReader _originalIn = global::System.Console.In;
        private readonly StringWriter _writer = new();

        public ConsoleRedirectionScope(string? input)
        {
            global::System.Console.SetOut(_writer);

            var normalizedInput = (input ?? string.Empty) + Environment.NewLine;
            global::System.Console.SetIn(new StringReader(normalizedInput));
        }

        public string ReadOutput() => _writer.ToString();

        public void Dispose()
        {
            global::System.Console.SetOut(_originalOut);
            global::System.Console.SetIn(_originalIn);
            _writer.Dispose();
        }
    }

    private sealed record WorkflowRunResult(string ConsoleOutput, IReadOnlyList<MenuItemEntity> MenuItems);
}
