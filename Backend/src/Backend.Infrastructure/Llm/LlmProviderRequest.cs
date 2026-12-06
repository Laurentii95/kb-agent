namespace Backend.Infrastructure.Llm;

/// <summary>What a provider client needs to send a conversation on behalf of a user.</summary>
/// <param name="ApiKey">The key of the tenant, in clear.</param>
/// <param name="ModelId">The identifier of the model in the API of its provider.</param>
/// <param name="MaxOutputTokens">The most tokens the reply may contain.</param>
/// <param name="UserId">The internal identifier of the user, sent as the opaque end-user identifier.</param>
public sealed record LlmProviderRequest(string ApiKey, string ModelId, int MaxOutputTokens, Guid UserId);
