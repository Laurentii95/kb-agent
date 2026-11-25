using Backend.Api.Endpoints.Common;
using Backend.Domain.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Backend.Api.Tests.Errors;

/// <summary>Adds endpoints that fail on purpose after the pipeline of the API, so its error handling applies to them.</summary>
public sealed class TestEndpointsStartupFilter : IStartupFilter
{
    /// <summary>Path of the endpoint that throws an exception whose message must never reach the client.</summary>
    public const string ThrowPath = "/test/throw";

    /// <summary>Path of the endpoint that answers with a validation error on the field <see cref="InvalidField"/>.</summary>
    public const string ValidationErrorPath = "/test/validation-error";

    /// <summary>Path of the endpoint that answers with a conflict error with the code <see cref="ConflictCode"/>.</summary>
    public const string ConflictPath = "/test/conflict";

    /// <summary>Text of the exception thrown by <see cref="ThrowPath"/>.</summary>
    public const string ExceptionCanary = "canary-7d1f0c2e internal detail";

    /// <summary>Field reported invalid by <see cref="ValidationErrorPath"/>.</summary>
    public const string InvalidField = "Address.Street";

    /// <summary>Code of the error returned by <see cref="ConflictPath"/>.</summary>
    public const string ConflictCode = "test.conflict";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        next(app);
        app.Map(ThrowPath, branch => branch.Run(_ => throw new InvalidOperationException(ExceptionCanary)));
        app.Map(ValidationErrorPath, branch => branch.Run(context => ErrorResults
            .Problem(Error.Validation([new FieldError(InvalidField, Error.ValidationFailedCode)]), context)
            .ExecuteAsync(context)));
        app.Map(ConflictPath, branch => branch.Run(context => ErrorResults
            .Problem(Error.Conflict(ConflictCode), context)
            .ExecuteAsync(context)));
    };
}
