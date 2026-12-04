using Backend.Api.Endpoints.Common;
using Backend.Application.Llm.UpdateLlmSettings;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.LlmSettings;

/// <summary>Changes the LLM settings of the active tenant.</summary>
public static class UpdateLlmSettings
{
    /// <summary>The LLM settings of the tenant.</summary>
    /// <param name="DefaultModelId">The catalog id of the default model, of a provider with a key; none to unset it.</param>
    public sealed record Request(string? DefaultModelId);

    /// <summary>Saves the LLM settings.</summary>
    /// <param name="request">The new settings.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; the invalid fields; forbidden unless the caller is an owner or an administrator.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateLlmSettingsCommand(request.DefaultModelId), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
