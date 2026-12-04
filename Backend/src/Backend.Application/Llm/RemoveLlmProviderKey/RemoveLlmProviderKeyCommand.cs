using Backend.Domain.Common;
using Backend.Domain.Llm;
using MediatR;

namespace Backend.Application.Llm.RemoveLlmProviderKey;

/// <summary>Removes the key of a provider from the active tenant; a default model of that provider is unset.</summary>
/// <param name="Provider">The provider whose key is removed.</param>
public sealed record RemoveLlmProviderKeyCommand(LlmProvider Provider) : IRequest<Result>;
