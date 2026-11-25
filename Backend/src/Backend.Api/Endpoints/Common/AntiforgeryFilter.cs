using Backend.Domain.Common;
using Microsoft.AspNetCore.Antiforgery;

namespace Backend.Api.Endpoints.Common;

/// <summary>
/// Protects cookie-authenticated endpoints from cross-site requests: safe requests receive the token in a cookie the
/// client can read, and every other request must send it back in a header.
/// </summary>
public sealed class AntiforgeryFilter : IEndpointFilter
{
    /// <summary>The cookie holding the token the client sends back in <see cref="HeaderName"/>.</summary>
    public const string TokenCookieName = "__Host-XSRF-TOKEN";

    /// <summary>The header carrying the token on requests that change data.</summary>
    public const string HeaderName = "X-XSRF-TOKEN";

    private const string InvalidTokenCode = "common.antiforgery_invalid";

    private readonly IAntiforgery _antiforgery;

    public AntiforgeryFilter(IAntiforgery antiforgery)
    {
        _antiforgery = antiforgery;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        if (IsSafe(httpContext.Request.Method))
        {
            IssueToken(httpContext);
            return await next(context);
        }

        return await _antiforgery.IsRequestValidAsync(httpContext)
            ? await next(context)
            : ErrorResults.Problem(Error.Forbidden(InvalidTokenCode), httpContext);
    }

    private static bool IsSafe(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

    private void IssueToken(HttpContext httpContext)
    {
        var token = _antiforgery.GetAndStoreTokens(httpContext).RequestToken
            ?? throw new InvalidOperationException("The antiforgery service issued no request token.");
        httpContext.Response.Cookies.Append(TokenCookieName, token, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
        });
    }
}
