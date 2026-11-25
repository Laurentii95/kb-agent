using System.Diagnostics.CodeAnalysis;

namespace Backend.Domain.Common;

/// <summary>The outcome of an operation that produces a value: the value or an expected error.</summary>
/// <typeparam name="T">The type of the value.</typeparam>
public sealed class Result<T> : IResultType<Result<T>>
{
    [AllowNull]
    private readonly T _value;

    private readonly Error? _error;

    private Result(T value)
    {
        _value = value;
    }

    private Result(Error error)
    {
        _value = default;
        _error = error;
    }

    public bool IsSuccess => _error is null;

    /// <summary>The value of a successful result; reading it on a failed result is a bug.</summary>
    public T Value => _error is null ? _value : throw new InvalidOperationException("A failed result has no value.");

    /// <summary>The error of a failed result; reading it on a successful result is a bug.</summary>
    public Error Error => _error ?? throw new InvalidOperationException("A successful result has no error.");

    /// <summary>Creates a successful result.</summary>
    /// <param name="value">The value of the operation.</param>
    /// <returns>The successful result.</returns>
    public static Result<T> Success(T value) => new(value);

    public static Result<T> Failure(Error error) => new(error);

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => new(error);
}
