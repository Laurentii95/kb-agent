using System.Text.Json;
using Backend.Application.Resources;
using Backend.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Backend.Api.Endpoints.Common;

/// <summary>Converts the expected errors of the use cases to problem responses in the caller's language.</summary>
public static class ErrorResults
{
    /// <summary>The extension of a problem response holding the stable error code clients may rely on.</summary>
    public const string CodeExtension = "code";

    private const char FieldPathSeparator = '.';

    /// <summary>Converts an expected error to a problem response, with its stable code and localized texts.</summary>
    /// <param name="error">The error returned by the use case.</param>
    /// <param name="httpContext">The current request, whose language the texts are in.</param>
    /// <returns>The problem response, with the status of the error type and, for validation errors, the invalid fields.</returns>
    public static ProblemHttpResult Problem(Error error, HttpContext httpContext)
    {
        var texts = httpContext.RequestServices.GetRequiredService<IStringLocalizer<ErrorTexts>>();
        var problem = error.Type == ErrorType.Validation
            ? new HttpValidationProblemDetails(LocalizeFields(error.Fields, texts))
            : new ProblemDetails();
        problem.Status = StatusCodeOf(error.Type);
        problem.Title = texts[TitleKeyOf(error.Type)];
        problem.Detail = texts[error.Code];
        problem.Extensions[CodeExtension] = error.Code;
        return TypedResults.Problem(problem);
    }

    private static Dictionary<string, string[]> LocalizeFields(IReadOnlyList<FieldError> fields, IStringLocalizer texts) =>
        fields
            .GroupBy(field => ToJsonPath(field.Field))
            .ToDictionary(group => group.Key, group => group.Select(field => texts[field.Code].Value).ToArray());

    private static string ToJsonPath(string field) =>
        string.Join(FieldPathSeparator, field.Split(FieldPathSeparator).Select(JsonNamingPolicy.CamelCase.ConvertName));

    private static int StatusCodeOf(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Failure => StatusCodes.Status422UnprocessableEntity,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown error type."),
    };

    private static string TitleKeyOf(ErrorType type) => type switch
    {
        ErrorType.Validation => "title.validation",
        ErrorType.Forbidden => "title.forbidden",
        ErrorType.NotFound => "title.not_found",
        ErrorType.Conflict => "title.conflict",
        ErrorType.Failure => "title.failure",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown error type."),
    };
}
