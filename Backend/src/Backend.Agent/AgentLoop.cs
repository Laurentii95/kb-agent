using Backend.Application.Agent;
using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Accounts;
using Backend.Domain.Agent;
using Backend.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Agent;

/// <summary>
/// Answers the questions of the current user with the default model of the tenant, when it is usable, which calls the
/// tools in a loop until it answers or the step limit is reached. Before a step that would exceed the token budget, or
/// when the model flags the request as expensive, the loop pauses until the user confirms the cost.
/// </summary>
public sealed class AgentLoop : IAgent
{
    private readonly ILlmClient _llmClient;

    private readonly IAppDbContext _dbContext;

    private readonly ICurrentUser _currentUser;

    private readonly IAgentCheckpoints _checkpoints;

    private readonly AgentRuns _runs;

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
        IAgentCheckpoints checkpoints,
        AgentRuns runs,
        AgentToolCaller toolCaller,
        IOptions<AgentOptions> options,
        IOptions<LlmModelCatalogOptions> catalog,
        TimeProvider timeProvider,
        ILogger<AgentLoop> logger)
    {
        _llmClient = llmClient;
        _dbContext = dbContext;
        _currentUser = currentUser;
        _checkpoints = checkpoints;
        _runs = runs;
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

    public async Task<Result<AgentOutcome>> AskAsync(
        IReadOnlyList<ConversationTurn> history, string question, Guid? confirmedAgentRequestId, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: { } tenantId })
        {
            return AccountErrors.SessionInvalid;
        }

        if (await AvailableModelAsync(cancellationToken) is not { } model)
        {
            return AgentErrors.ModelUnavailable;
        }

        await _checkpoints.DeleteExpiredAsync(_timeProvider.GetUtcNow(), cancellationToken);
        var conversation = ConversationOf(history, question);
        var run = confirmedAgentRequestId is { } pausedId
            ? await _runs.ResumeAsync((userId, tenantId), model.Id, conversation, pausedId, cancellationToken)
            : await _runs.StartAsync((userId, tenantId), model.Id, conversation, cancellationToken);
        if (!run.IsSuccess)
        {
            return run.Error;
        }

        return await RunAsync(run.Value, model, cancellationToken);
    }

    private async Task<LlmModelOptions?> AvailableModelAsync(CancellationToken cancellationToken)
    {
        var tenant = await _dbContext.Tenants.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (tenant?.DefaultLlmModelId is not { } defaultModelId)
        {
            return null;
        }

        var keyProviders = await _dbContext.TenantLlmKeys.Select(key => key.Provider).ToListAsync(cancellationToken);
        var usable = UsableLlmModels.Usable(_catalog.Models, keyProviders, tenant.EnabledLlmModelIds);
        return usable.FirstOrDefault(model => model.Id == defaultModelId);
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

    private async Task<AgentOutcome> RunAsync(AgentRun run, LlmModelOptions model, CancellationToken cancellationToken)
    {
        var request = run.Request;
        using var activity = AgentTelemetry.StartRequest(request);
        try
        {
            var outcome = await LoopAsync(run, model, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            LogOutcome(request);
            return outcome;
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

    private async Task<AgentOutcome> LoopAsync(AgentRun run, LlmModelOptions model, CancellationToken cancellationToken)
    {
        if (PendingCalls(run.Messages) is { Count: > 0 } pending)
        {
            await CallToolsAsync(run, pending, cancellationToken);
        }

        while (true)
        {
            long? projected = run.Request.Steps.Count == 0
                ? null
                : AgentBudget.ProjectedTokens(run.Request, run.Messages, _options.MaxOutputTokens);
            if (!run.Confirmed && projected > _options.SoftTokenBudget)
            {
                return Pause(run, model, AgentConfirmationReason.TokenBudgetReached);
            }

            var answerNow = run.Request.Steps.Count >= _options.MaxSteps - 1 || projected > _options.MaxTokenBudget;
            var response = await CallModelAsync(run.Request, run.Messages, answerNow ? _answerOptions : _toolOptions, cancellationToken);
            var calls = response.Messages.SelectMany(message => message.Contents).OfType<FunctionCallContent>().ToList();
            if (answerNow || calls.Count == 0)
            {
                return new AgentOutcome.Answered(Answer(run, response.Text));
            }

            run.Messages.AddRange(response.Messages);
            if (!run.Confirmed && calls.Any(call => call.Name == ExpensiveRequestFlag.Name))
            {
                return Pause(run, model, AgentConfirmationReason.ExpensiveRequest);
            }

            await CallToolsAsync(run, calls, cancellationToken);
        }
    }

    private static List<FunctionCallContent>? PendingCalls(IReadOnlyList<ChatMessage> messages) =>
        messages[^1].Role == ChatRole.Assistant ? [.. messages[^1].Contents.OfType<FunctionCallContent>()] : null;

    private async Task CallToolsAsync(AgentRun run, IReadOnlyList<FunctionCallContent> calls, CancellationToken cancellationToken)
    {
        run.Messages.Add(new ChatMessage(ChatRole.Tool, await _toolCaller.CallAsync(run.Request, calls, run.Retrieved, cancellationToken)));
        await _dbContext.SaveChangesAsync(cancellationToken);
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

    private AgentOutcome.ConfirmationRequired Pause(AgentRun run, LlmModelOptions model, AgentConfirmationReason reason)
    {
        run.Request.AwaitConfirmation();
        _checkpoints.Add(run.Request, run.Messages, _timeProvider.GetUtcNow() + _options.ConfirmationLifetime);
        return new AgentOutcome.ConfirmationRequired(AgentBudget.Confirmation(run.Request, run.Messages, model, _options, reason));
    }

    private AgentAnswer Answer(AgentRun run, string text)
    {
        var (kept, cited) = AgentCitations.Extract(text, run.Retrieved.ContainsKey);
        run.Request.RecordDocuments(cited, AgentDocumentAccess.Cited);
        run.Request.Complete(_timeProvider.GetUtcNow());
        return new AgentAnswer
        {
            AgentRequestId = run.Request.Id,
            Text = kept,
            Citations = cited.Select(documentId => new AgentCitation(documentId, run.Retrieved[documentId])).ToList(),
        };
    }

    private static AgentTokenUsage UsageOf(UsageDetails? usage)
    {
        long cacheWriteTokens = 0;
        usage?.AdditionalCounts?.TryGetValue(LlmUsageCounts.CacheWriteInputTokens, out cacheWriteTokens);
        return new AgentTokenUsage(
            usage?.InputTokenCount ?? 0, usage?.OutputTokenCount ?? 0, cacheWriteTokens, usage?.CachedInputTokenCount ?? 0);
    }

    private void LogOutcome(AgentRequest request) =>
        _logger.LogInformation(
            "Agent request {AgentRequestId} {Status} after {StepCount} steps on model {ModelId}: {InputTokens} input and {OutputTokens} output tokens",
            request.Id,
            request.Status,
            request.Steps.Count,
            request.ModelId,
            request.Usage.InputTokens,
            request.Usage.OutputTokens);
}
