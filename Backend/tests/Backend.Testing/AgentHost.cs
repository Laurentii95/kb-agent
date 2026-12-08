using Backend.Agent;
using Backend.Agent.Tools;
using Backend.Application;
using Backend.Application.Agent;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Infrastructure.Agent;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Retrieval;
using Backend.Infrastructure.Usage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Backend.Testing;

/// <summary>The agent with its real tools and retrieval, run for one user against the shared test database, with a scripted model.</summary>
public sealed class AgentHost : IAsyncDisposable
{
    private readonly ServiceProvider _provider;

    /// <summary>Creates the agent of a user.</summary>
    /// <param name="postgres">The shared test database.</param>
    /// <param name="user">The user the agent answers.</param>
    /// <param name="embeddings">The provider the searches are embedded with.</param>
    /// <param name="loggerFactory">The loggers of the agent and of the database; none when not given.</param>
    /// <param name="settings">Further configuration, such as the options of the agent.</param>
    public AgentHost(
        PostgresFixture postgres,
        TestUser user,
        IEmbeddingProvider embeddings,
        ILoggerFactory? loggerFactory = null,
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        var configuration = new Dictionary<string, string?>(settings ?? new Dictionary<string, string?>());
        TestLlmModels.AddSettings(configuration);
        var factory = loggerFactory ?? NullLoggerFactory.Instance;

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configuration).Build());
        services.AddSingleton(factory);
        services.AddLogging();
        services.AddSingleton<ICurrentUser>(user);
        services.AddScoped(_ => postgres.CreateDbContext(user, loggerFactory));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddSingleton<ILlmClient>(LlmClient);
        services.AddSingleton(embeddings);
        services.AddSingleton(TimeProvider.System);
        services.AddLlmModelCatalog();
        services.AddRetrieval();
        services.AddAgent();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddAgentCheckpoints();
        services.AddTenantUsageMeter();
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    /// <summary>The model of the agent, which answers with the scripted replies.</summary>
    public FakeLlmClient LlmClient { get; } = new();

    /// <summary>Asks the agent a question in a new scope, as one request of the user, expecting no pause for confirmation.</summary>
    /// <param name="question">The question.</param>
    /// <param name="history">The earlier turns of the conversation; none when not given.</param>
    /// <returns>The answer, or why the agent could not answer.</returns>
    public async Task<Result<AgentAnswer>> AskAsync(string question, IReadOnlyList<ConversationTurn>? history = null)
    {
        var outcome = await AskForOutcomeAsync(question, history);
        if (!outcome.IsSuccess)
        {
            return outcome.Error;
        }

        return outcome.Value is AgentOutcome.Answered answered
            ? answered.Answer
            : throw new InvalidOperationException("The agent paused for a confirmation of the cost.");
    }

    /// <summary>Asks the agent a question in a new scope, as one request of the user, which may pause for confirmation.</summary>
    /// <param name="question">The question.</param>
    /// <param name="history">The earlier turns of the conversation; none when not given.</param>
    /// <param name="confirmedAgentRequestId">The paused request whose cost the user confirmed; none for a new request.</param>
    /// <param name="modelId">The catalog id of the model chosen by the user; the default model when not given.</param>
    /// <returns>The answer or the cost to confirm, or why the agent could not answer.</returns>
    public async Task<Result<AgentOutcome>> AskForOutcomeAsync(
        string question, IReadOnlyList<ConversationTurn>? history = null, Guid? confirmedAgentRequestId = null, string? modelId = null)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAgent>()
            .AskAsync(history ?? [], question, modelId, confirmedAgentRequestId, TestContext.Current.CancellationToken);
    }

    /// <summary>Reads the name the model calls a tool of the agent by.</summary>
    /// <typeparam name="TTool">The tool.</typeparam>
    /// <returns>The name of the tool.</returns>
    public string ToolName<TTool>()
        where TTool : IAgentTool
    {
        using var scope = _provider.CreateScope();
        return scope.ServiceProvider.GetServices<IAgentTool>().OfType<TTool>().Single().Declaration.Name;
    }

    /// <summary>Gives the tenant of an owner a key of Anthropic and a default model, so its users can ask the agent.</summary>
    /// <param name="postgres">The shared test database.</param>
    /// <param name="owner">The owner of the tenant, acting in it.</param>
    /// <param name="modelId">The catalog id of the default model.</param>
    /// <returns>A task completed once the settings are stored.</returns>
    public static async Task ConfigureModelAsync(PostgresFixture postgres, TestUser owner, string modelId = TestLlmModels.Fast)
    {
        await using var context = postgres.CreateDbContext(owner);
        if (!await context.TenantLlmKeys.AnyAsync(TestContext.Current.CancellationToken))
        {
            context.TenantLlmKeys.Add(TenantLlmKey.Create(
                owner.ActiveTenantId, LlmProvider.Anthropic, "protected-test-key", "test", DateTimeOffset.UnixEpoch));
        }

        var tenant = await context.Tenants.SingleAsync(TestContext.Current.CancellationToken);
        tenant.ChangeLlmModels([modelId], modelId);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => _provider.DisposeAsync();
}
