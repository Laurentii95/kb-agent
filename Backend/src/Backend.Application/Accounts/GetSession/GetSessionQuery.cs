using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.GetSession;

/// <summary>Reads the session of the caller; anonymous callers have none.</summary>
public sealed record GetSessionQuery : IRequest<Result<SessionDto?>>;
