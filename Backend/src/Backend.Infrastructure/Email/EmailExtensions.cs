using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Backend.Infrastructure.Email;

/// <summary>Registration of email sending, used by the worker.</summary>
public static class EmailExtensions
{
    /// <summary>Registers the SMTP email sender and the localized layout, with options validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddEmail(this IServiceCollection services)
    {
        services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => options.Username is null == options.Password is null,
                $"{EmailOptions.SectionName}: the username and the password are set together.")
            .Validate<IHostEnvironment>(
                (options, environment) => !environment.IsProduction() || options.OverrideRecipient is null,
                $"{EmailOptions.SectionName}:{nameof(EmailOptions.OverrideRecipient)} is forbidden in Production.")
            .Validate<IHostEnvironment>(
                (options, environment) => !environment.IsStaging() || options.OverrideRecipient is not null,
                $"{EmailOptions.SectionName}:{nameof(EmailOptions.OverrideRecipient)} is required in Staging.")
            .ValidateOnStart();

        services.AddLocalization();
        services.AddSingleton<EmailLayout>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        return services;
    }
}
