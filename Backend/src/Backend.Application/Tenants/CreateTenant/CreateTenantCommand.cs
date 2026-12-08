using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Tenants.CreateTenant;

/// <summary>Creates a tenant owned by the signed-in user and makes it the active tenant of the session.</summary>
/// <param name="Name">The name of the new tenant.</param>
public sealed record CreateTenantCommand(string Name) : IRequest<Result<ActiveTenantDto>>, ITransactionalCommand;
