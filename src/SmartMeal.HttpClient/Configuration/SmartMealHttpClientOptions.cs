namespace SmartMeal.HttpClient.Configuration;

public sealed class SmartMealHttpClientOptions
{
    public const string SectionName = "Server:Http";

    public string BaseUrl { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
}
