namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Route table of the account of the caller: sign-up, email confirmation, sign-in with its second factor, session, its tenants and password reset.</summary>
public static class AccountEndpoints
{
    /// <summary>Maps the routes of the account group.</summary>
    /// <param name="api">The internal API route group.</param>
    public static void MapAccount(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/account").WithTags("Account");

        group.MapPost("/sign-up", SignUp.HandleAsync).WithName(nameof(SignUp));
        group.MapPost("/confirm-email", ConfirmEmail.HandleAsync).WithName(nameof(ConfirmEmail));
        group.MapPost("/resend-email-confirmation", ResendEmailConfirmation.HandleAsync).WithName(nameof(ResendEmailConfirmation));
        group.MapPost("/login", Login.HandleAsync).WithName(nameof(Login));
        group.MapPost("/login/authenticator-code", LoginWithAuthenticatorCode.HandleAsync).WithName(nameof(LoginWithAuthenticatorCode));
        group.MapPost("/login/recovery-code", LoginWithRecoveryCode.HandleAsync).WithName(nameof(LoginWithRecoveryCode));
        group.MapPost("/logout", Logout.HandleAsync).WithName(nameof(Logout));
        group.MapGet("/session", GetSession.HandleAsync).WithName(nameof(GetSession));
        group.MapPost("/tenants/search", SearchUserTenants.HandleAsync).WithName(nameof(SearchUserTenants))
            .RequireAuthorization();
        group.MapPost("/tenants/{id:guid}/switch", SwitchTenant.HandleAsync).WithName(nameof(SwitchTenant))
            .RequireAuthorization();
        group.MapPost("/request-password-reset", RequestPasswordReset.HandleAsync).WithName(nameof(RequestPasswordReset));
        group.MapPost("/reset-password", ResetPassword.HandleAsync).WithName(nameof(ResetPassword));
    }
}
