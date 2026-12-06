using Backend.Domain.Common;
using Backend.Domain.Llm;
using MediatR;

namespace Backend.Application.Llm.SetLlmProviderKey;

/// <summary>Sets or replaces the key of a provider in the active tenant, once the provider accepts it.</summary>
/// <param name="Provider">The provider the key belongs to.</param>
/// <param name="ApiKey">The key, in clear; it is never returned again.</param>
/// <param name="PaidTierConfirmed">Whether the owner confirmed the key belongs to a paid project, required by the providers whose free tier uses the content.</param>
public sealed record SetLlmProviderKeyCommand(LlmProvider Provider, string ApiKey, bool PaidTierConfirmed) : IRequest<Result>;
