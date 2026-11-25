using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.RequestPasswordReset;

/// <summary>Emails a link to choose a new password, when the address belongs to an account.</summary>
/// <param name="Email">The email address of the account.</param>
public sealed record RequestPasswordResetCommand(string Email) : IRequest<Result>;
