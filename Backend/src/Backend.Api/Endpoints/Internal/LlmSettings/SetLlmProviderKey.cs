using Backend.Api.Endpoints.Common;
using Backend.Application.Llm.SetLlmProviderKey;
using Backend.Domain.Llm;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.LlmSettings;

/// <summary>Sets or replaces the key of a provider, once the provider accepts it; the key is never returned again.</summary>
public static class SetLlmProviderKey
{
    /// <summary>The key of the provider.</summary>
    /// <param name="ApiKey">The key, in clear.</param>
    /// <param name="PaidTierConfirmed">Whether the owner confirmed the key belongs to a paid project; required for Gemini.</param>
    public sealed record Request(string ApiKey, bool PaidTierConfirmed);

    /// <summary>Verifies and stores the key.</summary>
    /// <param name="provider">The provider the key belongs to.</param>
    /// <param name="request">The key.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; the invalid fields, the key rejected by the provider and the missing paid tier confirmation included; the provider unreachable.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        LlmProvider provider, Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SetLlmProviderKeyCommand(provider, request.ApiKey, request.PaidTierConfirmed), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
