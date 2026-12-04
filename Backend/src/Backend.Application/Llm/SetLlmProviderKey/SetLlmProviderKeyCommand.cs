using Backend.Domain.Common;
using Backend.Domain.Llm;
using MediatR;

namespace Backend.Application.Llm.SetLlmProviderKey;

/// <summary>Sets or replaces the key of a provider in the active tenant, once the provider accepts it.</summary>
/// <param name="Provider">The provider the key belongs to.</param>
/// <param name="ApiKey">The key, in clear; it is never returned again.</param>
public sealed record SetLlmProviderKeyCommand(LlmProvider Provider, string ApiKey) : IRequest<Result>;
