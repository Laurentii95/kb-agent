using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.SwitchTenant;

/// <summary>Makes another tenant of the signed-in user the active tenant of the session.</summary>
/// <param name="TenantId">The tenant to work in.</param>
public sealed record SwitchTenantCommand(Guid TenantId) : IRequest<Result>;
