using SmartMeal.Domain.Common;
using SmartMeal.Domain.Models;

namespace SmartMeal.Domain.Contracts;

public interface IMenuOrderingClient
{
    Task<Result<IReadOnlyCollection<Dish>>> GetMenuAsync(bool withPrice, CancellationToken cancellationToken = default);

    Task<Result<string>> SendOrderAsync(Order order, CancellationToken cancellationToken = default);
}
