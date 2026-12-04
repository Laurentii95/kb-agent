using Backend.Api.Endpoints.Common;
using Backend.Application.Llm.RemoveLlmProviderKey;
using Backend.Domain.Llm;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.LlmSettings;

/// <summary>Removes the key of a provider; a default model of that provider is unset.</summary>
public static class RemoveLlmProviderKey
{
    /// <summary>Deletes the key.</summary>
    /// <param name="provider">The provider whose key is removed.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; not found when the tenant has no key of the provider.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        LlmProvider provider, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RemoveLlmProviderKeyCommand(provider), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
