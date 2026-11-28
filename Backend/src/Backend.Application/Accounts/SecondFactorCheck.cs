namespace Backend.Application.Accounts;

/// <summary>The result of checking the second factor of a sign-in.</summary>
/// <param name="Outcome">What the check found.</param>
/// <param name="Account">The account; absent when the outcome is <see cref="SecondFactorCheckOutcome.Invalid"/>.</param>
public sealed record SecondFactorCheck(SecondFactorCheckOutcome Outcome, UserAccount? Account);
