namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Route table of the account of the caller: sign-up and email confirmation.</summary>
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
    }
}
