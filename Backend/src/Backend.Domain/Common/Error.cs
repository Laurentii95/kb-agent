namespace Backend.Domain.Common;

/// <summary>An expected error, with a stable code that is also the key of its localized message.</summary>
public sealed record Error
{
    public const string ValidationFailedCode = "common.validation_failed";

    private Error(string code, ErrorType type, IReadOnlyList<FieldError> fields)
    {
        Code = code;
        Type = type;
        Fields = fields;
    }

    public string Code { get; }

    public ErrorType Type { get; }

    /// <summary>The errors of the single fields; empty unless the error is a validation error.</summary>
    public IReadOnlyList<FieldError> Fields { get; }

    /// <summary>Creates the error of a request with invalid fields.</summary>
    /// <param name="fields">The errors of the single fields.</param>
    /// <returns>A validation error.</returns>
    public static Error Validation(IReadOnlyList<FieldError> fields) =>
        new(ValidationFailedCode, ErrorType.Validation, fields);

    /// <summary>Creates the error of a resource that does not exist or that the caller cannot see.</summary>
    /// <param name="code">The stable code of the error.</param>
    /// <returns>A not found error.</returns>
    public static Error NotFound(string code) => new(code, ErrorType.NotFound, []);

    /// <summary>Creates the error of an operation the caller is not allowed to perform.</summary>
    /// <param name="code">The stable code of the error.</param>
    /// <returns>A forbidden error.</returns>
    public static Error Forbidden(string code) => new(code, ErrorType.Forbidden, []);

    /// <summary>Creates the error of an operation that conflicts with the current state.</summary>
    /// <param name="code">The stable code of the error.</param>
    /// <returns>A conflict error.</returns>
    public static Error Conflict(string code) => new(code, ErrorType.Conflict, []);

    /// <summary>Creates the error of an operation that breaks a business rule.</summary>
    /// <param name="code">The stable code of the error.</param>
    /// <returns>A failure error.</returns>
    public static Error Failure(string code) => new(code, ErrorType.Failure, []);
}
