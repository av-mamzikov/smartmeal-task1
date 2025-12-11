using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using SmartMeal.Domain.Common;
using SmartMeal.Domain.Contracts;
using SmartMeal.Domain.Models;
using SmartMeal.HttpClient.Configuration;
using SmartMeal.HttpClient.Transport;

namespace SmartMeal.HttpClient.Services;

public sealed class SmartMealHttpClientService(
  System.Net.Http.HttpClient httpClient,
  IOptions<SmartMealHttpClientOptions> options)
  : IMenuOrderingClient
{
  private static readonly MediaTypeHeaderValue _jsonMediaType = new(MediaTypeNames.Application.Json);

  private readonly System.Net.Http.HttpClient _httpClient =
    httpClient ?? throw new ArgumentNullException(nameof(httpClient));

  private readonly SmartMealHttpClientOptions _options =
    options?.Value ?? throw new ArgumentNullException(nameof(options));

  private readonly JsonSerializerOptions _serializerOptions = new()
  {
    PropertyNamingPolicy = null,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = false
  };

  public async Task<Result<IReadOnlyCollection<Dish>>> GetMenuAsync(bool withPrice,
    CancellationToken cancellationToken = default)
  {
    var request = new CommandRequest<GetMenuCommandParameters>(
      SmartMealCommands.GetMenu,
      new(withPrice));

    var response = await SendAsync<MenuItemsResponseData>(request, cancellationToken);
    if (!response.Success)
      return Result<IReadOnlyCollection<Dish>>.Failure(response.ErrorMessage ?? "Server returned an error.");

    if (response.Data is null) return Result<IReadOnlyCollection<Dish>>.Failure("Response data is empty.");

    var dishes = response.Data.MenuItems
      .Select(MapDish)
      .ToArray();

    return Result<IReadOnlyCollection<Dish>>.Success(dishes);
  }

  public async Task<Result<string>> SendOrderAsync(Order order, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(order);

    var items = order.Items
      .Select(i => new SendOrderMenuItemDto(i.DishId, i.Quantity.ToString(CultureInfo.InvariantCulture)))
      .ToArray();

    var request = new CommandRequest<SendOrderCommandParameters>(
      SmartMealCommands.SendOrder,
      new(order.Id, items));

    var response = await SendAsync<object?>(request, cancellationToken);
    if (!response.Success) return Result<string>.Failure(response.ErrorMessage ?? "Server returned an error.");

    return Result<string>.Success(order.Id);
  }

  private async Task<CommandResponse<TData>> SendAsync<TData>(
    object payload,
    CancellationToken cancellationToken)
  {
    var json = JsonSerializer.Serialize(payload, _serializerOptions);

    using var request = new HttpRequestMessage(HttpMethod.Post, string.Empty)
    {
      Content = new StringContent(json, Encoding.UTF8)
    };

    request.Headers.Authorization = new(
      "Basic",
      Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.Username}:{_options.Password}")));

    request.Content.Headers.ContentType = _jsonMediaType;

    using var response = await _httpClient.SendAsync(request, cancellationToken);
    response.EnsureSuccessStatusCode();

    await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
    var commandResponse =
      await JsonSerializer.DeserializeAsync<CommandResponse<TData>>(responseStream, _serializerOptions,
        cancellationToken)
      ?? throw new InvalidOperationException("Unable to deserialize response body.");

    return commandResponse;
  }

  private static Dish MapDish(MenuItemDto dto) =>
    new(
      dto.Id,
      dto.Article,
      dto.Name,
      dto.Price,
      dto.IsWeighted,
      dto.FullPath,
      dto.Barcodes);
}
