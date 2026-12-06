using Backend.Api.Endpoints.Common;
using Backend.Application.Llm.GetLlmSettings;
using Backend.Domain.Llm;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.LlmSettings;

/// <summary>Returns the LLM settings of the active tenant; the keys of the providers are never returned in clear.</summary>
public static class GetLlmSettings
{
    /// <summary>The LLM settings of the tenant.</summary>
    /// <param name="ProviderKeys">Every supported provider, with the state of its key.</param>
    /// <param name="DefaultModelId">The catalog id of the default model; none when no usable model is chosen.</param>
    /// <param name="Models">The models the tenant can enable: those of the providers with a key.</param>
    /// <param name="EnabledModelIds">The catalog ids of the enabled models among the models.</param>
    /// <param name="CanManageKeys">Whether the caller, an owner, sets and removes the keys of the providers.</param>
    public sealed record Response(
        IReadOnlyList<ProviderKey> ProviderKeys,
        string? DefaultModelId,
        IReadOnlyList<Model> Models,
        IReadOnlyList<string> EnabledModelIds,
        bool CanManageKeys);

    /// <summary>The state of the key of a provider.</summary>
    /// <param name="Provider">The provider.</param>
    /// <param name="KeySuffix">The last characters of the key; none when the tenant has no key.</param>
    /// <param name="UpdatedAt">When the key was last set; none when the tenant has no key.</param>
    /// <param name="PaidTierRequired">Whether a key is saved only once the owner confirms it belongs to a paid project.</param>
    public sealed record ProviderKey(LlmProvider Provider, string? KeySuffix, DateTimeOffset? UpdatedAt, bool PaidTierRequired);

    /// <summary>A model the tenant can enable.</summary>
    /// <param name="Id">The catalog id of the model.</param>
    /// <param name="Provider">The provider that serves the model.</param>
    /// <param name="DisplayName">The product name of the model.</param>
    /// <param name="Category">What the model is for.</param>
    public sealed record Model(string Id, LlmProvider Provider, string DisplayName, LlmModelCategory Category);

    /// <summary>Reads the LLM settings.</summary>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The settings; forbidden unless the caller is an owner or an administrator.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetLlmSettingsQuery(), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var settings = result.Value;
        return TypedResults.Ok(new Response(
            settings.ProviderKeys.Select(key => new ProviderKey(key.Provider, key.KeySuffix, key.UpdatedAt, key.PaidTierRequired)).ToList(),
            settings.DefaultModelId,
            settings.Models.Select(model => new Model(model.Id, model.Provider, model.DisplayName, model.Category)).ToList(),
            settings.EnabledModelIds,
            settings.CanManageKeys));
    }
}
