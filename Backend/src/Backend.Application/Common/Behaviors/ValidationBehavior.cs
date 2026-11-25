using Backend.Domain.Common;
using FluentValidation;
using MediatR;

namespace Backend.Application.Common.Behaviors;

/// <summary>Validates every command and query that returns a result, before its handler runs.</summary>
/// <typeparam name="TRequest">The command or query.</typeparam>
/// <typeparam name="TResponse">The result of its handler.</typeparam>
public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IResultType<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    /// <summary>Runs the validators of the request, and the rest of the pipeline only when the request is valid.</summary>
    /// <param name="request">The command or query.</param>
    /// <param name="next">The rest of the pipeline.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The result of the handler, or a validation error with the invalid fields.</returns>
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var context = new ValidationContext<TRequest>(request);
        var fields = new List<FieldError>();
        foreach (var validator in _validators)
        {
            var validation = await validator.ValidateAsync(context, cancellationToken);
            fields.AddRange(validation.Errors.Select(failure => new FieldError(failure.PropertyName, failure.ErrorCode)));
        }

        return fields.Count == 0 ? await next(cancellationToken) : TResponse.Failure(Error.Validation(fields));
    }
}
