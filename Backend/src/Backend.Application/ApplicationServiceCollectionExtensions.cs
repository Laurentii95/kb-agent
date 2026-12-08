using Backend.Application.Accounts;
using Backend.Application.Common;
using Backend.Application.Common.Behaviors;
using Backend.Application.Common.Jobs;
using Backend.Application.Documents;
using Backend.Application.Documents.Ingestion;
using Backend.Application.Invitations;
using Backend.Application.Llm;
using Backend.Application.Profile;
using Backend.Application.Tenants;
using System.ComponentModel.DataAnnotations;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Backend.Application;

/// <summary>Registration of the use cases and their pipeline.</summary>
public static class ApplicationServiceCollectionExtensions
{
    /// <summary>
    /// Registers either the handlers of the use cases or those of the background jobs, with their validators and
    /// pipeline behaviors: a process that does not run jobs can never run one inline, and the worker never needs the
    /// dependencies of the use cases.
    /// </summary>
    /// <param name="services">The application services.</param>
    /// <param name="jobHandlers">Whether to register the handlers of the background jobs, for the worker, instead of the use cases.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services, bool jobHandlers = false)
    {
        services.AddOptions<MediatROptions>()
            .BindConfiguration(MediatROptions.SectionName)
            .ValidateDataAnnotations()
            .Validate<IHostEnvironment>(
                (options, environment) => !environment.IsProduction() || !string.IsNullOrWhiteSpace(options.LicenseKey),
                $"{MediatROptions.SectionName}:{nameof(MediatROptions.LicenseKey)} is required in Production.")
            .ValidateOnStart();

        services.AddMediatR(configuration =>
        {
            configuration.LicenseKeyFactory = provider => provider.GetRequiredService<IOptions<MediatROptions>>().Value.LicenseKey;
            configuration.RegisterServicesFromAssembly(typeof(ApplicationServiceCollectionExtensions).Assembly);
            configuration.TypeEvaluator = type => IsJobHandler(type) == jobHandlers;
            configuration.AddOpenBehavior(typeof(TracingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
            configuration.AddOpenBehavior(typeof(TenantJobBehavior<,>));
            configuration.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });
        services.AddValidatorsFromAssembly(typeof(ApplicationServiceCollectionExtensions).Assembly);
        services.AddScoped<AccountAudit>();
        if (!jobHandlers)
        {
            services.AddScoped<AccountSignIn>();
            services.AddScoped<ProfilePassword>();
            services.AddScoped<InvitationLinks>();
            services.AddOptions<TenantOptions>()
                .BindConfiguration(TenantOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddOptions<InvitationOptions>()
                .BindConfiguration(InvitationOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddOptions<DocumentUploadOptions>()
                .BindConfiguration(DocumentUploadOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();
        }
        else
        {
            services.AddOptions<ChunkingOptions>()
                .BindConfiguration(ChunkingOptions.SectionName)
                .ValidateDataAnnotations()
                .Validate(
                    options => options.Overlap * 2 < options.MaxLength,
                    $"{ChunkingOptions.SectionName}:{nameof(ChunkingOptions.Overlap)} is less than half of {nameof(ChunkingOptions.MaxLength)}.")
                .ValidateOnStart();
            services.AddSingleton<TextChunker>();
        }

        return services;
    }

    /// <summary>Registers the links of the account emails, with the addresses of the web and admin apps validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddAccountLinks(this IServiceCollection services)
    {
        services.AddOptions<AccountLinksOptions>()
            .BindConfiguration(AccountLinksOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => options.WebBaseUrl.EndsWith('/'),
                $"{AccountLinksOptions.SectionName}:{nameof(AccountLinksOptions.WebBaseUrl)} ends with a slash.")
            .Validate(
                options => options.AdminBaseUrl.EndsWith('/'),
                $"{AccountLinksOptions.SectionName}:{nameof(AccountLinksOptions.AdminBaseUrl)} ends with a slash.")
            .ValidateOnStart();
        services.AddSingleton<AccountLinks>();
        return services;
    }

    /// <summary>Registers the catalog of the models tenants can use, validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddLlmModelCatalog(this IServiceCollection services)
    {
        services.AddOptions<LlmModelCatalogOptions>()
            .BindConfiguration(LlmModelCatalogOptions.SectionName)
            .Validate(options => options.Models.Count > 0, $"{LlmModelCatalogOptions.SectionName} has at least one model.")
            .Validate(
                options => options.Models.All(IsValidModel),
                $"{LlmModelCatalogOptions.SectionName}: every model has an id, a provider, a model id, a name, a category and prices.")
            .Validate(
                options => options.Models.DistinctBy(model => model.Id).Count() == options.Models.Count,
                $"{LlmModelCatalogOptions.SectionName}: the ids of the models are unique.")
            .ValidateOnStart();
        return services;
    }

    private static bool IsValidModel(LlmModelOptions model) =>
        Validator.TryValidateObject(model, new ValidationContext(model), validationResults: null, validateAllProperties: true);

    private static bool IsJobHandler(Type type) =>
        type.GetInterfaces().Any(contract => contract.IsGenericType
            && (contract.GetGenericTypeDefinition() == typeof(IRequestHandler<>)
                || contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
            && contract.GetGenericArguments()[0].IsAssignableTo(typeof(IJob)));
}
