using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SmartMeal.Console.Data;
using SmartMeal.Console.Data.Entities;
using SmartMeal.Console.Services;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SmartMeal.FunctionalTests;

public abstract class ConsoleWorkflowTestsBase
{
  protected const string Username = "functional-user";
  protected const string Password = "functional-pass";

  protected const string SuccessArticle = "A1004292";
  protected const string SecondArticle = "A1004293";

  protected const string MenuUnavailableMessage = "Сервер недоступен";
  protected const string OrderErrorMessage = "Ошибка отправки заказа.";

  protected static readonly (string Id, string Article, string Name, decimal Price, bool IsWeighted, string FullPath,
    string[] Barcodes)[] SuccessMenuItems =
    {
      ("5979224", "A1004292", "Каша гречневая", 50m, false, "ПРОИЗВОДСТВО\\Гарниры",
        new[] { "57890975627974236429" }),
      ("9084246", "A1004293", "Конфеты Коровка", 300m, true, "ДЕСЕРТЫ\\Развес", Array.Empty<string>())
    };

  protected static readonly (string Id, string Article, string Name, decimal Price, bool IsWeighted, string FullPath,
    string[] Barcodes)[] SingleMenuItemForOrderFailure =
    {
      ("5979224", "A1004292", "Каша гречневая", 50m, false, "ПРОИЗВОДСТВО\\Гарниры",
        new[] { "57890975627974236429" })
    };

  protected abstract ServiceProvider BuildServiceProviderForMenuAndOrderSuccess();

  protected abstract ServiceProvider BuildServiceProviderForMenuFailure();

  protected abstract ServiceProvider BuildServiceProviderForOrderFailure();

  [Fact]
  public async Task RunAsync_MenuAndOrderSuccess_WritesSuccessAndPersistsMenu()
  {
    using var serviceProvider = BuildServiceProviderForMenuAndOrderSuccess();

    var result = await RunWorkflowAsync(serviceProvider, "A1004292:1");

    Assert.Contains("УСПЕХ", result.ConsoleOutput, StringComparison.Ordinal);
    Assert.Collection(
      result.MenuItems,
      first =>
      {
        Assert.Equal(SuccessArticle, first.Article);
        Assert.Single(first.Barcodes);
      },
      second => { Assert.Equal(SecondArticle, second.Article); });
  }

  [Fact]
  public async Task RunAsync_MenuRequestFails_PrintsErrorAndStops()
  {
    using var serviceProvider = BuildServiceProviderForMenuFailure();

    var result = await RunWorkflowAsync(serviceProvider);

    Assert.Contains(MenuUnavailableMessage, result.ConsoleOutput, StringComparison.Ordinal);
    Assert.Empty(result.MenuItems);
  }

  [Fact]
  public async Task RunAsync_OrderSendFails_PrintsErrorMessage()
  {
    using var serviceProvider = BuildServiceProviderForOrderFailure();

    var result = await RunWorkflowAsync(serviceProvider, "A1004292:2");

    Assert.Contains(OrderErrorMessage, result.ConsoleOutput, StringComparison.Ordinal);
    Assert.Single(result.MenuItems);
  }

  protected static async Task<WorkflowRunResult> RunWorkflowAsync(ServiceProvider serviceProvider,
    string? orderInput = null)
  {
    using var scope = serviceProvider.CreateScope();

    var workflow = scope.ServiceProvider.GetRequiredService<ConsoleWorkflow>();
    var dbContext = scope.ServiceProvider.GetRequiredService<SmartMealDbContext>();

    using var consoleScope = new ConsoleRedirectionScope(orderInput);

    await workflow.RunAsync();

    var menuItems = await dbContext.MenuItems
      .Include(x => x.Barcodes)
      .AsNoTracking()
      .ToListAsync();

    return new(consoleScope.ReadOutput(), menuItems);
  }

  protected static ServiceProvider BuildServiceProvider(Action<IServiceCollection> configureTransport)
  {
    var services = new ServiceCollection();
    services.AddLogging(builder => builder.AddProvider(NullLoggerProvider.Instance));

    services.AddDbContext<SmartMealDbContext>(options =>
    {
      options.UseInMemoryDatabase($"smartmeal-tests-{Guid.NewGuid()}");
    });

    services.AddScoped<ConsoleWorkflow>();

    configureTransport(services);

    return services.BuildServiceProvider(new ServiceProviderOptions
    {
      ValidateScopes = true
    });
  }

  protected static object CreateMenuItem(
    string id,
    string article,
    string name,
    decimal price,
    bool isWeighted,
    string fullPath,
    IEnumerable<string> barcodes) =>
    new
    {
      Id = id,
      Article = article,
      Name = name,
      Price = price,
      IsWeighted = isWeighted,
      FullPath = fullPath,
      Barcodes = barcodes.ToArray()
    };

  private sealed class ConsoleRedirectionScope : IDisposable
  {
    private readonly TextReader _originalIn = System.Console.In;
    private readonly TextWriter _originalOut = System.Console.Out;
    private readonly StringWriter _writer = new();

    public ConsoleRedirectionScope(string? input)
    {
      System.Console.SetOut(_writer);

      var normalizedInput = (input ?? string.Empty) + Environment.NewLine;
      System.Console.SetIn(new StringReader(normalizedInput));
    }

    public void Dispose()
    {
      System.Console.SetOut(_originalOut);
      System.Console.SetIn(_originalIn);
      _writer.Dispose();
    }

    public string ReadOutput() => _writer.ToString();
  }

  public sealed record WorkflowRunResult(string ConsoleOutput, IReadOnlyList<MenuItemEntity> MenuItems);
}
