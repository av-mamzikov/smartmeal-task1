using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SmartMeal.Domain.Contracts;
using SmartMeal.FunctionalTests.Infrastructure;
using SmartMeal.HttpClient.Configuration;
using SmartMeal.HttpClient.Services;

namespace SmartMeal.FunctionalTests;

public sealed class ConsoleWorkflowHttpTests : ConsoleWorkflowTestsBase
{
  protected override ServiceProvider BuildServiceProviderForMenuAndOrderSuccess()
  {
    FakeSmartMealApiHandler HandlerFactory()
    {
      return new(Username, Password,
        new Dictionary<string, Func<FakeSmartMealRequest, FakeSmartMealResponse>>(StringComparer.Ordinal)
        {
          ["GetMenu"] = _ => FakeSmartMealResponseFactory.Success("GetMenu",
            new
            {
              MenuItems = SuccessMenuItems.Select(x =>
                  CreateMenuItem(x.Id, x.Article, x.Name, x.Price, x.IsWeighted, x.FullPath, x.Barcodes))
                .ToArray()
            }),
          ["SendOrder"] = _ => FakeSmartMealResponseFactory.Success("SendOrder")
        });
    }

    return BuildServiceProvider(services =>
    {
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
        client.BaseAddress = new(httpOptions.BaseUrl);
        client.Timeout = httpOptions.Timeout;
      }).ConfigurePrimaryHttpMessageHandler(() => HandlerFactory());

      services.AddScoped<IMenuOrderingClient>(sp => sp.GetRequiredService<SmartMealHttpClientService>());
    });
  }

  protected override ServiceProvider BuildServiceProviderForMenuFailure()
  {
    FakeSmartMealApiHandler HandlerFactory()
    {
      return new(Username, Password,
        new Dictionary<string, Func<FakeSmartMealRequest, FakeSmartMealResponse>>(StringComparer.Ordinal)
          { ["GetMenu"] = _ => FakeSmartMealResponseFactory.Failure("GetMenu", MenuUnavailableMessage) });
    }

    return BuildServiceProvider(services =>
    {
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
        client.BaseAddress = new(httpOptions.BaseUrl);
        client.Timeout = httpOptions.Timeout;
      }).ConfigurePrimaryHttpMessageHandler(() => HandlerFactory());

      services.AddScoped<IMenuOrderingClient>(sp => sp.GetRequiredService<SmartMealHttpClientService>());
    });
  }

  protected override ServiceProvider BuildServiceProviderForOrderFailure()
  {
    FakeSmartMealApiHandler HandlerFactory()
    {
      return new(Username, Password,
        new Dictionary<string, Func<FakeSmartMealRequest, FakeSmartMealResponse>>(StringComparer.Ordinal)
        {
          ["GetMenu"] = _ => FakeSmartMealResponseFactory.Success("GetMenu",
            new
            {
              MenuItems = SingleMenuItemForOrderFailure.Select(x =>
                  CreateMenuItem(x.Id, x.Article, x.Name, x.Price, x.IsWeighted, x.FullPath, x.Barcodes))
                .ToArray()
            }),
          ["SendOrder"] = _ => FakeSmartMealResponseFactory.Failure("SendOrder", OrderErrorMessage)
        });
    }

    return BuildServiceProvider(services =>
    {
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
        client.BaseAddress = new(httpOptions.BaseUrl);
        client.Timeout = httpOptions.Timeout;
      }).ConfigurePrimaryHttpMessageHandler(() => HandlerFactory());

      services.AddScoped<IMenuOrderingClient>(sp => sp.GetRequiredService<SmartMealHttpClientService>());
    });
  }
}
