using AwesomeAssertions;
using Backend.Application.Common.Behaviors;
using Backend.Domain.Common;
using FluentValidation;
using MediatR;
using Xunit;

namespace Backend.Application.Tests.Common.Behaviors;

public sealed class ValidationBehaviorTests
{
    private const string HandledValue = "handled";

    private const string NameRequiredCode = "test.name_required";

    [Fact]
    public async Task Returns_the_invalid_fields_without_running_the_handler_when_the_request_is_invalid()
    {
        var behavior = new ValidationBehavior<TestCommand, Result<string>>([new TestCommandValidator()]);
        var handled = false;

        var result = await behavior.Handle(new TestCommand(string.Empty), _ =>
        {
            handled = true;
            return Task.FromResult<Result<string>>(HandledValue);
        }, TestContext.Current.CancellationToken);

        handled.Should().BeFalse();
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().BeEquivalentTo(new
        {
            Code = Error.ValidationFailedCode,
            Type = ErrorType.Validation,
            Fields = new[] { new FieldError(nameof(TestCommand.Name), NameRequiredCode) },
        });
    }

    [Fact]
    public async Task Returns_the_result_of_the_handler_when_the_request_is_valid()
    {
        var behavior = new ValidationBehavior<TestCommand, Result<string>>([new TestCommandValidator()]);

        var result = await behavior.Handle(
            new TestCommand("Contracts"), _ => Task.FromResult<Result<string>>(HandledValue), TestContext.Current.CancellationToken);

        result.Value.Should().Be(HandledValue);
    }

    [Fact]
    public async Task Returns_the_result_of_the_handler_when_the_request_has_no_validator()
    {
        var behavior = new ValidationBehavior<TestCommand, Result<string>>([]);

        var result = await behavior.Handle(
            new TestCommand(string.Empty), _ => Task.FromResult<Result<string>>(HandledValue), TestContext.Current.CancellationToken);

        result.Value.Should().Be(HandledValue);
    }

    private sealed record TestCommand(string Name) : IRequest<Result<string>>;

    private sealed class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator()
        {
            RuleFor(command => command.Name).NotEmpty().WithErrorCode(NameRequiredCode);
        }
    }
}
