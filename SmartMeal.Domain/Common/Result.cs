using System.Diagnostics.CodeAnalysis;

namespace SmartMeal.Domain.Common;

public sealed class Result<T>
{
    private Result(bool isSuccess, T? value, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorMessage = errorMessage;
    }

    public bool IsSuccess { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    public T? Value { get; }

    public string? ErrorMessage { get; }

    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(true, value, null);
    }

    public static Result<T> Failure(string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
        {
            throw new ArgumentException("Error message is required for failure result.", nameof(errorMessage));
        }

        return new Result<T>(false, default, errorMessage);
    }
}
