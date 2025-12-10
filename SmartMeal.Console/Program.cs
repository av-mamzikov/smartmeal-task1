using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using SmartMeal.Console.Data;
using SmartMeal.Console.Services;
using SmartMeal.Domain.Contracts;
using SmartMeal.HttpClient.Configuration;
using SmartMeal.HttpClient.Services;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File($"test-sms-console-app-{DateTime.UtcNow:yyyyMMdd}.log")
    .CreateLogger();

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddSerilog();

builder.Services.Configure<SmartMealHttpClientOptions>(
    builder.Configuration.GetSection(SmartMealHttpClientOptions.SectionName));

builder.Services.AddHttpClient<SmartMealHttpClientService>((sp, httpClient) =>
{
    var options = sp.GetRequiredService<IOptions<SmartMealHttpClientOptions>>().Value;
    httpClient.BaseAddress = new Uri(options.BaseUrl);
    httpClient.Timeout = options.Timeout;
});

builder.Services.AddScoped<IMenuOrderingClient>(sp => sp.GetRequiredService<SmartMealHttpClientService>());

builder.Services.AddDbContext<SmartMealDbContext>((sp, options) =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("Default")
                           ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

    options.UseNpgsql(connectionString);
});

builder.Services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();
builder.Services.AddScoped<ConsoleWorkflow>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
    await initializer.InitializeAsync();

    var workflow = scope.ServiceProvider.GetRequiredService<ConsoleWorkflow>();
    await workflow.RunAsync();
}

Log.CloseAndFlush();
