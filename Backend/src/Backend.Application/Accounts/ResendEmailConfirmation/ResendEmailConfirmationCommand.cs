using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.ResendEmailConfirmation;

/// <summary>Sends the email confirmation link again, to an account whose address is not confirmed yet.</summary>
/// <param name="Email">The email address of the account.</param>
public sealed record ResendEmailConfirmationCommand(string Email) : IRequest<Result>;
