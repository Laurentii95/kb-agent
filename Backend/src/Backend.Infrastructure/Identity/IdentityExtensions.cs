using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.Identity;

/// <summary>Registration of the user accounts and of the authentication cookie of the web UI.</summary>
public static class IdentityExtensions
{
    private const string CookieName = "__Host-kb-agent";

    private const string TwoFactorCookieName = "__Host-kb-agent-two-factor";

    private const int MaxFailedAccessAttempts = 5;

    private static readonly TimeSpan TwoFactorStepLifetime = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Registers the user accounts stored in the application database, with the password policy, lockout, email
    /// confirmation and two-factor authentication, the authentication cookie validated against the membership in the
    /// active tenant on every request and answering 401 and 403 instead of redirecting, and the short-lived cookie of
    /// the two-factor step.
    /// </summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddIdentityAccounts(this IServiceCollection services)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddIdentityCore<User>(ConfigureIdentity)
            .AddUserStore<ProtectedUserStore>()
            .AddSignInManager()
            .AddDefaultTokenProviders();
        services.ConfigureApplicationCookie(ConfigureCookie);
        services.Configure<CookieAuthenticationOptions>(IdentityConstants.TwoFactorUserIdScheme, ConfigureTwoFactorCookie);
        services.Configure<SecurityStampValidatorOptions>(options => options.OnRefreshingPrincipal = KeepSessionClaims);
        services.AddAuthorizationBuilder().AddTenantPolicies();
        services.AddOptions<TwoFactorOptions>()
            .BindConfiguration(TwoFactorOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<IUserAccounts, UserAccounts>();
        services.AddScoped<ISessionCookie, SessionCookie>();
        services.AddScoped<ITwoFactorAccounts, TwoFactorAccounts>();
        services.AddScoped<ITenantMembers, TenantMembers>();
        services.AddScoped<IUserTenants, UserTenants>();
        services.AddScoped<ITenantCreationLock, TenantCreationLock>();
        return services;
    }

    private static void ConfigureIdentity(IdentityOptions options)
    {
        options.Password.RequiredLength = PasswordPolicy.MinLength;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
        options.Lockout.MaxFailedAccessAttempts = MaxFailedAccessAttempts;
        options.Lockout.DefaultLockoutTimeSpan = LockoutDuration;
        options.Lockout.AllowedForNewUsers = true;
        options.SignIn.RequireConfirmedEmail = true;
        options.User.RequireUniqueEmail = true;
    }

    private static void ConfigureCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Events.OnValidatePrincipal = SessionMembershipValidator.ValidateAsync;
        options.Events.OnRedirectToLogin = context => AnswerWithStatus(context, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => AnswerWithStatus(context, StatusCodes.Status403Forbidden);
    }

    private static void ConfigureTwoFactorCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = TwoFactorCookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TwoFactorStepLifetime;
        options.SlidingExpiration = false;
    }

    private static Task KeepSessionClaims(SecurityStampRefreshingPrincipalContext context)
    {
        if (context.NewPrincipal?.Identity is ClaimsIdentity identity && context.CurrentPrincipal is { } current)
        {
            identity.AddClaims(CurrentUserClaimTypes.Session
                .Select(current.FindFirst)
                .OfType<Claim>()
                .Select(claim => new Claim(claim.Type, claim.Value)));
        }

        return Task.CompletedTask;
    }

    private static Task AnswerWithStatus(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
    {
        context.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
