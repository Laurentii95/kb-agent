namespace Backend.Domain.Common;

/// <summary>The kinds of expected error, each answered with its own HTTP status.</summary>
public enum ErrorType
{
    Validation = 1,
    NotFound = 2,
    Forbidden = 3,
    Conflict = 4,
    Failure = 5,
}
