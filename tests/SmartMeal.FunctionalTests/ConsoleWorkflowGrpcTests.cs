using Microsoft.Extensions.DependencyInjection;
using SmartMeal.Domain.Contracts;
using SmartMeal.FunctionalTests.Infrastructure;
using SmartMeal.GrpcClient.Services;
using Sms.Test;

namespace SmartMeal.FunctionalTests;

public sealed class ConsoleWorkflowGrpcTests : ConsoleWorkflowTestsBase
{
  protected override ServiceProvider BuildServiceProviderForMenuAndOrderSuccess()
  {
    var handler = new FakeSmartMealGrpcApiHandler(
      _ =>
      {
        var response = new GetMenuResponse { Success = true };

        response.MenuItems.AddRange(SuccessMenuItems.Select(CreateProtoMenuItem));

        return response;
      },
      _ => new()
      {
        Success = true
      });

    return BuildServiceProvider(services =>
    {
      services.AddSingleton<SmsTestService.SmsTestServiceClient>(handler);
      services.AddScoped<IMenuOrderingClient, SmartMealGrpcClientService>();
    });
  }

  protected override ServiceProvider BuildServiceProviderForMenuFailure()
  {
    var handler = new FakeSmartMealGrpcApiHandler(
      _ => new()
      {
        Success = false,
        ErrorMessage = MenuUnavailableMessage
      },
      _ => new()
      {
        Success = true
      });

    return BuildServiceProvider(services =>
    {
      services.AddSingleton<SmsTestService.SmsTestServiceClient>(handler);
      services.AddScoped<IMenuOrderingClient, SmartMealGrpcClientService>();
    });
  }

  protected override ServiceProvider BuildServiceProviderForOrderFailure()
  {
    var handler = new FakeSmartMealGrpcApiHandler(
      _ =>
      {
        var response = new GetMenuResponse { Success = true };

        response.MenuItems.AddRange(
          SingleMenuItemForOrderFailure.Select(CreateProtoMenuItem));

        return response;
      },
      _ => new()
      {
        Success = false,
        ErrorMessage = OrderErrorMessage
      });

    return BuildServiceProvider(services =>
    {
      services.AddSingleton<SmsTestService.SmsTestServiceClient>(handler);
      services.AddScoped<IMenuOrderingClient, SmartMealGrpcClientService>();
    });
  }

  private static MenuItem CreateProtoMenuItem(
    (string Id, string Article, string Name, decimal Price, bool IsWeighted, string FullPath, string[] Barcodes) x)
    =>
      new()
      {
        Id = x.Id,
        Article = x.Article,
        Name = x.Name,
        Price = (double)x.Price,
        IsWeighted = x.IsWeighted,
        FullPath = x.FullPath,
        Barcodes = { x.Barcodes }
      };
}
