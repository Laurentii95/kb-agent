using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Llm.UpdateLlmSettings;

/// <summary>Changes the LLM settings of the active tenant.</summary>
/// <param name="DefaultModelId">The catalog id of the default model, or <see langword="null"/> for none.</param>
public sealed record UpdateLlmSettingsCommand(string? DefaultModelId) : IRequest<Result>;
