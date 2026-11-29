using FluentValidation;

namespace Backend.Application.Documents.UpdateDocument;

/// <summary>Validates the new name of a document.</summary>
public sealed class UpdateDocumentValidator : AbstractValidator<UpdateDocumentCommand>
{
    public UpdateDocumentValidator()
    {
        RuleFor(command => command.Name).ValidDocumentName();
    }
}
