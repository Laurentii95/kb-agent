using Backend.Domain.Documents;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace Backend.Application.Documents.UploadDocument;

/// <summary>Validates the presence, the name, the format and the size of an uploaded file.</summary>
public sealed class UploadDocumentValidator : AbstractValidator<UploadDocumentCommand>
{
    public UploadDocumentValidator(IOptions<DocumentUploadOptions> options)
    {
        var maxSizeBytes = options.Value.MaxSizeBytes;
        RuleFor(command => command.File)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithErrorCode(DocumentErrors.FileRequiredCode)
            .Must(file => file is not { } uploaded || DocumentRules.IsValidName(uploaded.Name))
            .WithErrorCode(DocumentErrors.NameInvalidCode)
            .Must(file => file is not { } uploaded || DocumentFormats.FromFileName(uploaded.Name) is not null)
            .WithErrorCode(DocumentErrors.FormatUnsupportedCode)
            .Must(file => file is not { } uploaded || uploaded.SizeBytes is > 0 && uploaded.SizeBytes <= maxSizeBytes)
            .WithErrorCode(DocumentErrors.FileSizeInvalidCode);
    }
}
