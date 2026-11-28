namespace Backend.Application.Accounts;

/// <summary>The result of checking the password of an account, at sign-in or to confirm a change of the account.</summary>
/// <param name="Outcome">What the check found.</param>
/// <param name="Account">The account; absent when the outcome is <see cref="PasswordCheckOutcome.InvalidCredentials"/>.</param>
public sealed record PasswordCheck(PasswordCheckOutcome Outcome, UserAccount? Account);
