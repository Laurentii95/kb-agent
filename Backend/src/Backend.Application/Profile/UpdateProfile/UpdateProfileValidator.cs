using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Profile.UpdateProfile;

/// <summary>Validates the preferences of a profile.</summary>
public sealed class UpdateProfileValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileValidator()
    {
        RuleFor(command => command.Language).IsInEnum().WithErrorCode(AccountErrors.LanguageInvalidCode);
        RuleFor(command => command.Theme).IsInEnum().WithErrorCode(AccountErrors.ThemeInvalidCode);
    }
}
