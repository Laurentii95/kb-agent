using Backend.Application.Common.Abstractions;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Common.Behaviors;

/// <summary>Runs every transactional command in one transaction, committed only when the command succeeds.</summary>
/// <typeparam name="TRequest">The transactional command.</typeparam>
/// <typeparam name="TResponse">The result of its handler.</typeparam>
public sealed class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ITransactionalCommand
    where TResponse : IResultType<TResponse>
{
    private readonly IAppDbContext _dbContext;

    public TransactionBehavior(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>Runs the rest of the pipeline in a transaction, retried as a whole on transient database failures.</summary>
    /// <param name="request">The command.</param>
    /// <param name="next">The rest of the pipeline.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The result of the handler; its changes are committed only when it is a success.</returns>
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken) =>
        _dbContext.ExecuteInTransactionAsync(
            token => next(token), response => response.IsSuccess, cancellationToken);
}
