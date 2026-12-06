using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Llm.UpdateLlmSettings;

/// <summary>
/// Changes the models enabled in the active tenant and its default model together; the enabled models of providers
/// without a key are kept.
/// </summary>
/// <param name="EnabledModelIds">The catalog ids of the enabled models, among those of the providers with a key.</param>
/// <param name="DefaultModelId">The catalog id of the default model, one of the enabled models; <see langword="null"/> only when none is enabled.</param>
public sealed record UpdateLlmSettingsCommand(IReadOnlyList<string> EnabledModelIds, string? DefaultModelId) : IRequest<Result>;
