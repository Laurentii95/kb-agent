using Backend.Application.Agent;
using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Accounts;
using Backend.Domain.Agent;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Agent;

/// <summary>
/// Answers the questions of the current user with the default model of the tenant, when it is usable, which calls the tools in a loop
/// until it answers or the step limit is reached.
/// </summary>
public sealed class AgentLoop : IAgent
{
    private readonly ILlmClient _llmClient;

    private readonly IAppDbContext _dbContext;

    private readonly ICurrentUser _currentUser;

    private readonly TimeProvider _timeProvider;

    private readonly ILogger<AgentLoop> _logger;

    private readonly AgentOptions _options;

    private readonly LlmModelCatalogOptions _catalog;

    private readonly AgentToolCaller _toolCaller;

    private readonly ChatOptions _toolOptions;

    private readonly ChatOptions _answerOptions;

    public AgentLoop(
        ILlmClient llmClient,
        IAppDbContext dbContext,
        ICurrentUser currentUser,
        AgentToolCaller toolCaller,
        IOptions<AgentOptions> options,
        IOptions<LlmModelCatalogOptions> catalog,
        TimeProvider timeProvider,
        ILogger<AgentLoop> logger)
    {
        _llmClient = llmClient;
        _dbContext = dbContext;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
        _logger = logger;
        _options = options.Value;
        _catalog = catalog.Value;
        _toolCaller = toolCaller;
        _toolOptions = new ChatOptions
        {
            Tools = [.. toolCaller.Declarations],
            ToolMode = ChatToolMode.Auto,
            MaxOutputTokens = _options.MaxOutputTokens,
        };
        _answerOptions = _toolOptions.Clone();
        _answerOptions.ToolMode = ChatToolMode.None;
    }

    public async Task<Result<AgentAnswer>> AskAsync(
        IReadOnlyList<ConversationTurn> history, string question, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: { } tenantId })
        {
            return AccountErrors.SessionInvalid;
        }

        if (await AvailableModelIdAsync(cancellationToken) is not { } modelId)
        {
            return AgentErrors.ModelUnavailable;
        }

        var request = AgentRequest.Start(tenantId, (AuditActorType.User, userId), modelId, _timeProvider.GetUtcNow());
        _dbContext.AgentRequests.Add(request);
        await _dbContext.SaveChangesAsync(cancellationToken);
        using var activity = AgentTelemetry.StartRequest(request);
        try
        {
            var answer = await RunAsync(request, ConversationOf(history, question), cancellationToken);
            request.Complete(_timeProvider.GetUtcNow());
            await _dbContext.SaveChangesAsync(cancellationToken);
            LogCompleted(request);
            return answer;
        }
        catch (Exception)
        {
            request.Fail(_timeProvider.GetUtcNow());
            await _dbContext.SaveChangesAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            AgentTelemetry.RecordOutcome(request);
        }
    }

    private async Task<string?> AvailableModelIdAsync(CancellationToken cancellationToken)
    {
        var tenant = await _dbContext.Tenants.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (tenant?.DefaultLlmModelId is not { } defaultModelId)
        {
            return null;
        }

        var keyProviders = await _dbContext.TenantLlmKeys.Select(key => key.Provider).ToListAsync(cancellationToken);
        var usable = UsableLlmModels.Usable(_catalog.Models, keyProviders, tenant.EnabledLlmModelIds);
        return usable.Any(model => model.Id == defaultModelId) ? defaultModelId : null;
    }

    private List<ChatMessage> ConversationOf(IReadOnlyList<ConversationTurn> history, string question)
    {
        List<ChatMessage> messages = [new(ChatRole.System, AgentPrompt.System)];
        foreach (var turn in history.TakeLast(_options.MaxHistoryTurns))
        {
            messages.Add(new ChatMessage(ChatRole.User, turn.Question));
            messages.Add(new ChatMessage(ChatRole.Assistant, turn.Answer));
        }

        messages.Add(new ChatMessage(ChatRole.User, question));
        return messages;
    }

    private async Task<AgentAnswer> RunAsync(AgentRequest request, List<ChatMessage> messages, CancellationToken cancellationToken)
    {
        Dictionary<Guid, string> retrieved = [];
        while (true)
        {
            var lastStep = request.Steps.Count == _options.MaxSteps - 1;
            var response = await CallModelAsync(request, messages, lastStep ? _answerOptions : _toolOptions, cancellationToken);
            var calls = response.Messages.SelectMany(message => message.Contents).OfType<FunctionCallContent>().ToList();
            if (lastStep || calls.Count == 0)
            {
                return Answer(request, response.Text, retrieved);
            }

            messages.AddRange(response.Messages);
            messages.Add(new ChatMessage(ChatRole.Tool, await _toolCaller.CallAsync(request, calls, retrieved, cancellationToken)));
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<ChatResponse> CallModelAsync(
        AgentRequest request, List<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken)
    {
        using var activity = AgentTelemetry.StartStep(request.Steps.Count);
        var response = await _llmClient.GetResponseAsync(request.ModelId, messages, options, cancellationToken);
        var usage = UsageOf(response.Usage);
        request.RecordStep(usage);
        AgentTelemetry.RecordStep(activity, request.ModelId, usage);
        return response;
    }

    private static AgentAnswer Answer(AgentRequest request, string text, Dictionary<Guid, string> retrieved)
    {
        var (kept, cited) = AgentCitations.Extract(text, retrieved.ContainsKey);
        request.RecordDocuments(cited, AgentDocumentAccess.Cited);
        return new AgentAnswer
        {
            AgentRequestId = request.Id,
            Text = kept,
            Citations = cited.Select(documentId => new AgentCitation(documentId, retrieved[documentId])).ToList(),
        };
    }

    private static AgentTokenUsage UsageOf(UsageDetails? usage)
    {
        long cacheWriteTokens = 0;
        usage?.AdditionalCounts?.TryGetValue(LlmUsageCounts.CacheWriteInputTokens, out cacheWriteTokens);
        return new AgentTokenUsage(
            usage?.InputTokenCount ?? 0, usage?.OutputTokenCount ?? 0, cacheWriteTokens, usage?.CachedInputTokenCount ?? 0);
    }

    private void LogCompleted(AgentRequest request) =>
        _logger.LogInformation(
            "Agent request {AgentRequestId} completed in {StepCount} steps on model {ModelId}: {InputTokens} input and {OutputTokens} output tokens",
            request.Id,
            request.Steps.Count,
            request.ModelId,
            request.Steps.Sum(step => step.InputTokens),
            request.Steps.Sum(step => step.OutputTokens));
}
