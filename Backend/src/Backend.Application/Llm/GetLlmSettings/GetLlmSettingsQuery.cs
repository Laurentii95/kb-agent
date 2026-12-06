using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Llm.GetLlmSettings;

/// <summary>Reads the LLM settings of the active tenant: its provider keys, never in clear, its enabled models and its default model.</summary>
public sealed record GetLlmSettingsQuery : IRequest<Result<LlmSettingsDto>>;
