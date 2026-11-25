namespace Backend.Domain.Common;

/// <summary>A validation error of one field of a request.</summary>
/// <param name="Field">The path of the field in the request.</param>
/// <param name="Code">The stable code of the error, also the key of its localized message.</param>
public sealed record FieldError(string Field, string Code);
