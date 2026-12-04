namespace Backend.Domain.Agent;

/// <summary>One call to the model within a request to the agent, with the tokens it consumed.</summary>
public sealed class AgentRequestStep
{
    private AgentRequestStep()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid AgentRequestId { get; private set; }

    /// <summary>The position of the step in its request, from zero.</summary>
    public int Ordinal { get; private set; }

    public long InputTokens { get; private set; }

    public long OutputTokens { get; private set; }

    public long CacheWriteTokens { get; private set; }

    public long CacheReadTokens { get; private set; }

    internal static AgentRequestStep Create(AgentRequest request, int ordinal, AgentTokenUsage usage) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = request.TenantId,
            AgentRequestId = request.Id,
            Ordinal = ordinal,
            InputTokens = usage.InputTokens,
            OutputTokens = usage.OutputTokens,
            CacheWriteTokens = usage.CacheWriteTokens,
            CacheReadTokens = usage.CacheReadTokens,
        };
}
