using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace SmartMeal.Console.Data;

internal sealed class DatabaseInitializer(SmartMealDbContext dbContext, ILogger<DatabaseInitializer> logger)
  : IDatabaseInitializer
{
  public async Task InitializeAsync(CancellationToken cancellationToken = default)
  {
    logger.LogInformation("Ensuring database is up-to-date...");

    await dbContext.Database.MigrateAsync(cancellationToken);

    logger.LogInformation("Database schema is ready.");
  }
}
