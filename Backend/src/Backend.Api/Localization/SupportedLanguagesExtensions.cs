using Microsoft.AspNetCore.Localization;

namespace Backend.Api.Localization;

/// <summary>Registration of the languages the API answers in.</summary>
public static class SupportedLanguagesExtensions
{
    private const string DefaultLanguage = "en";

    private static readonly string[] SupportedLanguages = ["en", "it", "de", "es"];

    /// <summary>Registers the localized texts and resolves the language of each request from its Accept-Language header, falling back to English.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddSupportedLanguages(this IServiceCollection services)
    {
        services.AddLocalization();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            options.SetDefaultCulture(DefaultLanguage)
                .AddSupportedCultures(SupportedLanguages)
                .AddSupportedUICultures(SupportedLanguages);
            options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
        });
        return services;
    }
}
