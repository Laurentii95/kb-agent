using FluentValidation;

namespace Backend.Application.Collections.UpdateCollection;

/// <summary>Validates the new name and description of a collection.</summary>
public sealed class UpdateCollectionValidator : AbstractValidator<UpdateCollectionCommand>
{
    public UpdateCollectionValidator()
    {
        RuleFor(command => command.Name).ValidCollectionName();
        RuleFor(command => command.Description).ValidCollectionDescription();
    }
}
