using Backend.Application;
using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Backend.Infrastructure.Agent;
using Backend.Infrastructure.Embeddings;
using Backend.Infrastructure.Ingestion;
using Backend.Infrastructure.Llm;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Retrieval;
using Backend.Infrastructure.Usage;
using Backend.Testing;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Backend.Agent.Evaluation;

/// <summary>Registration of the evaluation, with the agent, the ingestion and the models as they are deployed.</summary>
internal static class EvaluationServices
{
    /// <summary>Registers the evaluation for the owner of the tenant it runs in.</summary>
    /// <param name="services">The services of the evaluation.</param>
    /// <param name="postgres">The database of the run.</param>
    /// <param name="owner">The owner of the tenant of the run, acting in it.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddEvaluation(this IServiceCollection services, PostgresFixture postgres, TestUser owner)
    {
        services.AddOptions<EvaluationOptions>()
            .BindConfiguration(EvaluationOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate<IOptions<LlmModelCatalogOptions>>(
                (options, catalog) => IsAnthropicModel(catalog.Value, options.ModelId) && IsAnthropicModel(catalog.Value, options.JudgeModelId),
                $"{EvaluationOptions.SectionName}: {nameof(EvaluationOptions.ModelId)} and {nameof(EvaluationOptions.JudgeModelId)} are Anthropic models of the catalog.")
            .Validate(
                options => !options.AcceptBaseline || string.IsNullOrWhiteSpace(options.CaseIds),
                $"{EvaluationOptions.SectionName}: a baseline is accepted only from a run of every case, without {nameof(EvaluationOptions.CaseIds)}.")
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(owner);
        services.AddSingleton<ICurrentUser>(owner);
        services.AddScoped(_ => postgres.CreateDbContext(owner));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddSingleton<IObjectStorage, InMemoryObjectStorage>();
        services.AddSingleton<IDocumentStatusNotifier, RecordingDocumentStatusNotifier>();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();

        services.AddApplication(jobHandlers: true);
        services.AddLlmModelCatalog();
        services.AddLlm();
        services.AddEmbeddings();
        services.AddIngestion();
        services.AddRetrieval();
        services.AddAgent();
        services.AddAgentCheckpoints();
        services.AddTenantUsageMeter();

        services.AddScoped<EvaluationWorkspace>();
        services.AddScoped<FactJudge>();
        services.AddSingleton<EvaluationRunner>();
        services.AddSingleton<EvaluationRun>();
        return services;
    }

    private static bool IsAnthropicModel(LlmModelCatalogOptions catalog, string modelId) =>
        catalog.Models.Any(model => model.Id == modelId && model.Provider is LlmProvider.Anthropic);
}
