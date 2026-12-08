using Backend.Api.Endpoints.Common;
using Backend.Api.Endpoints.Internal.Account;
using Backend.Api.Endpoints.Internal.Audit;
using Backend.Api.Endpoints.Internal.Collections;
using Backend.Api.Endpoints.Internal.Conversations;
using Backend.Api.Endpoints.Internal.Documents;
using Backend.Api.Endpoints.Internal.Info;
using Backend.Api.Endpoints.Internal.Invitations;
using Backend.Api.Endpoints.Internal.LlmModels;
using Backend.Api.Endpoints.Internal.LlmSettings;
using Backend.Api.Endpoints.Internal.MemberLlmAccess;
using Backend.Api.Endpoints.Internal.Members;
using Backend.Api.Endpoints.Internal.Profile;
using Backend.Api.Endpoints.Internal.TenantInvitations;
using Backend.Api.Endpoints.Internal.Tenants;
using Backend.Api.Endpoints.Internal.UsageLimit;
using Backend.Infrastructure.Identity;
using Microsoft.AspNetCore.OpenApi;

namespace Backend.Api.Endpoints.Internal;

/// <summary>The internal API, consumed only by our own client apps (never by integrators): route prefix and OpenAPI document.</summary>
public static class InternalApi
{
    /// <summary>Name of the internal OpenAPI document, served at <c>/openapi/internal.json</c>.</summary>
    public const string DocumentName = "internal";

    private const string RoutePrefix = "/api/internal";

    private const string AntiforgeryCookieName = "__Host-kb-agent-antiforgery";

    /// <summary>Registers the internal OpenAPI document.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddInternalApiOpenApi(this IServiceCollection services)
        => services.AddOpenApi(DocumentName, options => options.CreateSchemaReferenceId = CreateSchemaReferenceId);

    /// <summary>Registers the antiforgery tokens required by the cookie-authenticated internal API.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddInternalApiAntiforgery(this IServiceCollection services) =>
        services.AddAntiforgery(options =>
        {
            options.HeaderName = AntiforgeryFilter.HeaderName;
            options.Cookie.Name = AntiforgeryCookieName;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });

    /// <summary>
    /// Maps the route groups of the internal API, every one protected by the antiforgery filter; the administration
    /// groups are open only to the owners and the administrators of the active tenant.
    /// </summary>
    /// <param name="app">The application route builder.</param>
    /// <returns>The internal API route group.</returns>
    public static RouteGroupBuilder MapInternalApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup(RoutePrefix).WithGroupName(DocumentName).AddEndpointFilter<AntiforgeryFilter>();

        api.MapAccount();
        api.MapTenants();
        api.MapInvitations();
        api.MapProfile();
        api.MapCollections();
        api.MapDocuments();
        api.MapConversations();
        api.MapLlmModels();
        api.MapInfo();

        var admin = api.MapGroup("/admin").RequireAuthorization(Policies.TenantAdmin);
        admin.MapLlmSettings();
        admin.MapUsageLimit();
        admin.MapTenantInvitations();
        admin.MapMembers();
        admin.MapMemberLlmAccess();
        admin.MapAudit();

        return api;
    }

    private static string? CreateSchemaReferenceId(System.Text.Json.Serialization.Metadata.JsonTypeInfo typeInfo)
        => typeInfo.Type.DeclaringType is { } endpoint
            ? endpoint.Name + typeInfo.Type.Name
            : OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo);
}
