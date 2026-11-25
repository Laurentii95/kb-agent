using Backend.Api.Endpoints.Common;
using Backend.Application.Resources;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Backend.Api.Errors;

/// <summary>
/// Answers malformed requests with a bad request problem, and logs every unexpected exception once answering with a
/// generic problem; neither response contains internal details.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private const string UnexpectedTitleKey = "title.unexpected";

    private const string UnexpectedCode = "common.unexpected_error";

    private const string MalformedTitleKey = "title.validation";

    private const string MalformedCode = "common.request_invalid";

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
        var endpoint = httpContext.GetEndpoint()?.DisplayName;
        if (exception is BadHttpRequestException malformed)
        {
            _logger.LogWarning("Malformed request to {Method} {Endpoint}", httpContext.Request.Method, endpoint);
            return await WriteProblemAsync(httpContext, malformed.StatusCode, MalformedTitleKey, MalformedCode);
        }

        _logger.LogError(exception, "Unexpected error while handling {Method} {Endpoint}", httpContext.Request.Method, endpoint);
        return await WriteProblemAsync(
            httpContext, StatusCodes.Status500InternalServerError, UnexpectedTitleKey, UnexpectedCode);
    }

    private async ValueTask<bool> WriteProblemAsync(HttpContext httpContext, int status, string titleKey, string code)
    {
        httpContext.Response.StatusCode = status;
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = _texts[titleKey],
                Detail = _texts[code],
                Extensions = { [ErrorResults.CodeExtension] = code },
            },
        });
    }
}
