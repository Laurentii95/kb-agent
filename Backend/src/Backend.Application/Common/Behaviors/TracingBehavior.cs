using MediatR;

namespace Backend.Application.Common.Behaviors;

/// <summary>Traces every command and query as one span named after its type.</summary>
/// <typeparam name="TRequest">The command or query.</typeparam>
/// <typeparam name="TResponse">The result of its handler.</typeparam>
public sealed class TracingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    /// <summary>Runs the rest of the pipeline inside a span.</summary>
    /// <param name="request">The command or query.</param>
    /// <param name="next">The rest of the pipeline.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The result of the handler.</returns>
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        using var activity = ApplicationActivitySource.Instance.StartActivity(typeof(TRequest).Name);
        return await next(cancellationToken);
    }
}
