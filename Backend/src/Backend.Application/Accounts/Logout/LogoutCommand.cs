using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.Logout;

/// <summary>Ends the session of the caller.</summary>
public sealed record LogoutCommand : IRequest<Result>;
