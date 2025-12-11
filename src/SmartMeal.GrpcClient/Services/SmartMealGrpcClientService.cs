using System.Globalization;
using SmartMeal.Domain.Common;
using SmartMeal.Domain.Contracts;
using SmartMeal.Domain.Models;
using Sms.Test;
using DomainOrder = SmartMeal.Domain.Models.Order;
using DomainOrderItem = SmartMeal.Domain.Models.OrderItem;
using ProtoMenuItem = Sms.Test.MenuItem;
using ProtoOrder = Sms.Test.Order;
using ProtoOrderItem = Sms.Test.OrderItem;

namespace SmartMeal.GrpcClient.Services;

public sealed class SmartMealGrpcClientService(SmsTestService.SmsTestServiceClient client) : IMenuOrderingClient
{
  private readonly SmsTestService.SmsTestServiceClient _client =
    client ?? throw new ArgumentNullException(nameof(client));

  public async Task<Result<IReadOnlyCollection<Dish>>> GetMenuAsync(bool withPrice,
    CancellationToken cancellationToken = default)
  {
    var response = await _client.GetMenuAsync(new() { Value = withPrice }, cancellationToken: cancellationToken)
      .ResponseAsync;

    if (!response.Success)
      return Result<IReadOnlyCollection<Dish>>.Failure(response.ErrorMessage ?? "Server returned an error.");

    var dishes = response.MenuItems
      .Select(MapDish)
      .ToArray();

    return Result<IReadOnlyCollection<Dish>>.Success(dishes);
  }

  public async Task<Result<string>> SendOrderAsync(DomainOrder order, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(order);

    var request = new ProtoOrder
    {
      Id = order.Id
    };

    request.OrderItems.AddRange(order.Items.Select(MapOrderItem));

    var response = await _client.SendOrderAsync(request, cancellationToken: cancellationToken).ResponseAsync;

    if (!response.Success) return Result<string>.Failure(response.ErrorMessage ?? "Server returned an error.");

    return Result<string>.Success(order.Id);
  }

  private static Dish MapDish(ProtoMenuItem dto) =>
    new(
      dto.Id,
      dto.Article,
      dto.Name,
      Convert.ToDecimal(dto.Price, CultureInfo.InvariantCulture),
      dto.IsWeighted,
      dto.FullPath,
      dto.Barcodes);

  private static ProtoOrderItem MapOrderItem(DomainOrderItem item) =>
    new()
    {
      Id = item.DishId,
      Quantity = Convert.ToDouble(item.Quantity, CultureInfo.InvariantCulture)
    };
}
