using Backend.Api.Endpoints.Common;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Api.Tests;

/// <summary>Clients of the internal API that, like the web apps, send back the antiforgery token they last received.</summary>
public static class AntiforgeryClient
{
    private const string SessionPath = "/api/internal/account/session";

    /// <summary>Creates a client and reads the session, which issues its first antiforgery token.</summary>
    /// <param name="factory">The API host.</param>
    /// <returns>A client sending the antiforgery token on every request.</returns>
    public static async Task<HttpClient> CreateAsync(ApiFactory factory)
    {
        var client = factory.CreateClient();
        await RenewTokenAsync(client);
        return client;
    }

    /// <summary>Reads the session, as the web apps do after sign-in and sign-out, and sends the token it issues from now on.</summary>
    /// <param name="client">The client.</param>
    /// <returns>The response of the session endpoint.</returns>
    public static async Task<HttpResponseMessage> RenewTokenAsync(HttpClient client)
    {
        var response = await client.GetAsync(SessionPath, TestContext.Current.CancellationToken);
        var token = SetCookieHeaderValue.ParseList(response.Headers.GetValues(HeaderNames.SetCookie).ToList())
            .Single(cookie => cookie.Name == AntiforgeryFilter.TokenCookieName).Value.Value
            ?? throw new InvalidOperationException("The antiforgery cookie has no value.");
        client.DefaultRequestHeaders.Remove(AntiforgeryFilter.HeaderName);
        client.DefaultRequestHeaders.Add(AntiforgeryFilter.HeaderName, token);
        return response;
    }
}
