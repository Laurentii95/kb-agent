namespace Backend.Api.Endpoints.Internal.Profile;

/// <summary>Route table of the profile of the signed-in caller: preferences and two-factor authentication.</summary>
public static class ProfileEndpoints
{
    /// <summary>Maps the routes of the profile group, open only to signed-in callers.</summary>
    /// <param name="api">The internal API route group.</param>
    public static void MapProfile(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/profile").WithTags("Profile").RequireAuthorization();

        group.MapGet("/", GetProfile.HandleAsync).WithName(nameof(GetProfile));
        group.MapPut("/", UpdateProfile.HandleAsync).WithName(nameof(UpdateProfile));
        group.MapPost("/two-factor/setup", SetUpTwoFactor.HandleAsync).WithName(nameof(SetUpTwoFactor));
        group.MapPost("/two-factor/enable", EnableTwoFactor.HandleAsync).WithName(nameof(EnableTwoFactor));
        group.MapPost("/two-factor/disable", DisableTwoFactor.HandleAsync).WithName(nameof(DisableTwoFactor));
        group.MapPost("/two-factor/renew-recovery-codes", RenewRecoveryCodes.HandleAsync).WithName(nameof(RenewRecoveryCodes));
    }
}
