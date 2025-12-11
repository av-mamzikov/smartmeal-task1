using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace SmartMeal.FunctionalTests.Infrastructure;

internal sealed class FakeSmartMealApiHandler : HttpMessageHandler
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = false
    };

    private readonly IReadOnlyDictionary<string, Func<FakeSmartMealRequest, FakeSmartMealResponse>> _handlers;
    private readonly string _expectedAuthorizationParameter;

    public FakeSmartMealApiHandler(
        string username,
        string password,
        IReadOnlyDictionary<string, Func<FakeSmartMealRequest, FakeSmartMealResponse>> handlers)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        if (handlers is null || handlers.Count == 0)
        {
            throw new ArgumentException("At least one handler must be provided.", nameof(handlers));
        }

        _handlers = handlers;
        _expectedAuthorizationParameter = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Headers.Authorization is not { Scheme: "Basic" } authorization ||
            authorization.Parameter != _expectedAuthorizationParameter)
        {
            throw new InvalidOperationException("Unexpected Authorization header.");
        }

        var body = request.Content is null
            ? "{}"
            : await request.Content.ReadAsStringAsync(cancellationToken);

        using var document = JsonDocument.Parse(body);
        var payload = document.RootElement.Clone();

        if (!payload.TryGetProperty("Command", out var commandProperty) || commandProperty.ValueKind != JsonValueKind.String)
        {
            throw new InvalidOperationException("Command property is missing in request payload.");
        }

        var command = commandProperty.GetString() ?? string.Empty;

        if (!_handlers.TryGetValue(command, out var handler))
        {
            throw new InvalidOperationException($"No handler registered for command '{command}'.");
        }

        var responsePayload = handler(new FakeSmartMealRequest(command, payload));
        return CreateHttpResponse(responsePayload);
    }

    private static HttpResponseMessage CreateHttpResponse(FakeSmartMealResponse payload)
    {
        var json = JsonSerializer.Serialize(payload, SerializerOptions);
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }
}

internal sealed record FakeSmartMealRequest(string Command, JsonElement Body);

internal sealed record FakeSmartMealResponse(string Command, bool Success, object? Data = null, string? ErrorMessage = null);

internal static class FakeSmartMealResponseFactory
{
    public static FakeSmartMealResponse Success(string command, object? data = null)
        => new(command, true, data, null);

    public static FakeSmartMealResponse Failure(string command, string errorMessage)
        => new(command, false, null, errorMessage);
}
