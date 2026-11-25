namespace Backend.Domain.Common;

/// <summary>A result that is either a success or an expected error.</summary>
/// <typeparam name="TSelf">The result type itself.</typeparam>
public interface IResultType<TSelf>
    where TSelf : IResultType<TSelf>
{
    /// <summary>Whether the operation succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>Creates a failed result.</summary>
    /// <param name="error">The error of the operation.</param>
    /// <returns>The failed result.</returns>
    public static abstract TSelf Failure(Error error);
}
