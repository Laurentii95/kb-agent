namespace Backend.Domain.Common;

/// <summary>The outcome of an operation without a value: a success or an expected error.</summary>
public sealed class Result : IResultType<Result>
{
    private static readonly Result SuccessResult = new(null);

    private readonly Error? _error;

    private Result(Error? error)
    {
        _error = error;
    }

    public bool IsSuccess => _error is null;

    /// <summary>The error of a failed result; reading it on a successful result is a bug.</summary>
    public Error Error => _error ?? throw new InvalidOperationException("A successful result has no error.");

    /// <summary>Creates a successful result.</summary>
    /// <returns>The successful result.</returns>
    public static Result Success() => SuccessResult;

    public static Result Failure(Error error) => new(error);

    public static implicit operator Result(Error error) => new(error);
}
