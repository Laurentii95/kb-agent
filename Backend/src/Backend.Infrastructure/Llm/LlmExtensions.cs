using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.Llm;

/// <summary>Registration of the LLM providers and of the protection of the tenant keys.</summary>
public static class LlmExtensions
{
    /// <summary>Registers the LLM client, the HTTP client of each provider and the key protector, with options validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddLlm(this IServiceCollection services)
    {
        services.AddOptions<AnthropicOptions>()
            .BindConfiguration(AnthropicOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient(AnthropicLlmClient.HttpClientName);
        services.AddSingleton<LlmKeyProtector>();
        services.AddSingleton<ILlmKeyProtector>(provider => provider.GetRequiredService<LlmKeyProtector>());
        services.AddScoped<ILlmClient, AnthropicLlmClient>();
        return services;
    }
}
