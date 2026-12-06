using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.Llm;

/// <summary>Registration of the LLM providers and of the protection of the tenant keys.</summary>
public static class LlmExtensions
{
    /// <summary>Registers the LLM client, the client of each provider with its HTTP client, and the key protector, with options validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddLlm(this IServiceCollection services)
    {
        services.AddOptions<AnthropicOptions>()
            .BindConfiguration(AnthropicOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<OpenAIOptions>()
            .BindConfiguration(OpenAIOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<GeminiOptions>()
            .BindConfiguration(GeminiOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient(AnthropicLlmClient.HttpClientName);
        services.AddHttpClient(OpenAILlmClient.HttpClientName);
        services.AddHttpClient(GeminiLlmClient.HttpClientName);
        services.AddSingleton<LlmKeyProtector>();
        services.AddSingleton<ILlmKeyProtector>(provider => provider.GetRequiredService<LlmKeyProtector>());
        services.AddSingleton<ILlmProviderClient, AnthropicLlmClient>();
        services.AddSingleton<ILlmProviderClient, OpenAILlmClient>();
        services.AddSingleton<ILlmProviderClient, GeminiLlmClient>();
        services.AddScoped<ILlmClient, LlmClient>();
        return services;
    }
}
