using Backend.Application.Llm.SetLlmProviderKey;
using Backend.Application.Llm.UpdateLlmSettings;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using MediatR;

namespace Backend.Application.Tests.Llm;

/// <summary>Sends the LLM settings use cases as a test user, signed in to the tenant set on it.</summary>
public sealed class LlmCaller
{
    /// <summary>A key accepted by the fake LLM client.</summary>
    public const string ApiKey = "sk-ant-test-key-1234";

    private readonly ApplicationHost _host;

    public LlmCaller(ApplicationHost host)
    {
        _host = host;
    }

    /// <summary>Sends a command or query as the given user.</summary>
    /// <param name="user">The caller, signed in to its active tenant with its role there.</param>
    /// <param name="request">The command or query.</param>
    /// <typeparam name="TResponse">The result of its handler.</typeparam>
    /// <returns>The result of the handler.</returns>
    public async Task<TResponse> SendAsAsync<TResponse>(TestUser user, IRequest<TResponse> request)
    {
        var caller = AccountScenarios.SignedIn(user.Id, user.ActiveTenantId, user.TenantRole ?? TenantRole.Member);
        return (await _host.SendInRequestAsync(request, caller)).Response;
    }

    /// <summary>Sets the Anthropic key of the tenant of an owner, optionally with a default model, the only one enabled.</summary>
    /// <param name="owner">The owner of the tenant.</param>
    /// <param name="defaultModelId">The model to enable and choose as default once the key is set, if any.</param>
    /// <returns>A task completed once the settings are saved.</returns>
    public async Task SetUpAsync(TestUser owner, string? defaultModelId = null)
    {
        await SendAsAsync(owner, new SetLlmProviderKeyCommand(LlmProvider.Anthropic, ApiKey, PaidTierConfirmed: false));
        if (defaultModelId is not null)
        {
            await SendAsAsync(owner, new UpdateLlmSettingsCommand([defaultModelId], defaultModelId));
        }
    }
}
