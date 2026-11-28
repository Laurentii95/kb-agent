using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Profile.UpdateProfile;

/// <summary>Changes the preferences of the signed-in caller.</summary>
/// <param name="Language">The language of the UI and of the emails.</param>
/// <param name="Theme">The color theme of the UI.</param>
public sealed record UpdateProfileCommand(Language Language, Theme Theme) : IRequest<Result>;
