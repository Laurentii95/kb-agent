using Backend.Infrastructure.Identity;

namespace Backend.Api.Endpoints.Internal.LlmSettings;

/// <summary>Route table of the LLM settings of the active tenant: the keys of the providers and the default model.</summary>
public static class LlmSettingsEndpoints
{
    /// <summary>Maps the routes of the LLM settings group; the keys of the providers are managed by the owners only.</summary>
    /// <param name="admin">The administration route group of the internal API.</param>
    public static void MapLlmSettings(this RouteGroupBuilder admin)
    {
        var group = admin.MapGroup("/llm-settings").WithTags("LlmSettings");

        group.MapGet("/", GetLlmSettings.HandleAsync).WithName(nameof(GetLlmSettings));
        group.MapPut("/", UpdateLlmSettings.HandleAsync).WithName(nameof(UpdateLlmSettings));
        group.MapPut("/provider-keys/{provider}", SetLlmProviderKey.HandleAsync).WithName(nameof(SetLlmProviderKey))
            .RequireAuthorization(Policies.TenantOwner);
        group.MapDelete("/provider-keys/{provider}", RemoveLlmProviderKey.HandleAsync).WithName(nameof(RemoveLlmProviderKey))
            .RequireAuthorization(Policies.TenantOwner);
    }
}
