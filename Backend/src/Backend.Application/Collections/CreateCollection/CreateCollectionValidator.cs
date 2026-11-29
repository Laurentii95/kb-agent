using FluentValidation;

namespace Backend.Application.Collections.CreateCollection;

/// <summary>Validates the name and the description of a new collection.</summary>
public sealed class CreateCollectionValidator : AbstractValidator<CreateCollectionCommand>
{
    public CreateCollectionValidator()
    {
        RuleFor(command => command.Name).ValidCollectionName();
        RuleFor(command => command.Description).ValidCollectionDescription();
    }
}
