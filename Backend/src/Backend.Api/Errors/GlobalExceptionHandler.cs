using Backend.Api.Endpoints.Common;
using Backend.Application.Resources;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Backend.Api.Errors;

/// <summary>Logs every unexpected exception once and answers with a generic problem response, without internal details.</summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private const string TitleKey = "title.unexpected";

    private const string Code = "common.unexpected_error";

    private readonly IProblemDetailsService _problemDetailsService;

    private readonly IStringLocalizer<ErrorTexts> _texts;

    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        IStringLocalizer<ErrorTexts> texts,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _texts = texts;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Unexpected error while handling {Method} {Endpoint}",
            httpContext.Request.Method, httpContext.GetEndpoint()?.DisplayName);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = _texts[TitleKey],
                Detail = _texts[Code],
                Extensions = { [ErrorResults.CodeExtension] = Code },
            },
        });
    }
}
