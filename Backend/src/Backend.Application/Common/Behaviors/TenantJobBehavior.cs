using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Jobs;
using MediatR;

namespace Backend.Application.Common.Behaviors;

/// <summary>Runs every tenant job in its tenant, so query filters and Row-Level Security show only that tenant's data.</summary>
/// <typeparam name="TRequest">The tenant job.</typeparam>
/// <typeparam name="TResponse">The result of its handler.</typeparam>
public sealed class TenantJobBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ITenantJob
{
    private readonly IAccountContext _accountContext;

    public TenantJobBehavior(IAccountContext accountContext)
    {
        _accountContext = accountContext;
    }

    /// <summary>Enters the tenant of the job, then runs the rest of the pipeline.</summary>
    /// <param name="request">The job.</param>
    /// <param name="next">The rest of the pipeline.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The result of the handler.</returns>
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        await _accountContext.ActInTenantAsync(request.TenantId, cancellationToken);
        return await next(cancellationToken);
    }
}
