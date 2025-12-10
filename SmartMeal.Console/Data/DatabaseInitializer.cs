using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace SmartMeal.Console.Data;

internal sealed class DatabaseInitializer : IDatabaseInitializer
{
    private readonly SmartMealDbContext _dbContext;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(SmartMealDbContext dbContext, ILogger<DatabaseInitializer> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Ensuring database is up-to-date...");

        await _dbContext.Database.MigrateAsync(cancellationToken);

        _logger.LogInformation("Database schema is ready.");
    }
}
