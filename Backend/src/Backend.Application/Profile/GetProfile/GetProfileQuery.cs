using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Profile.GetProfile;

/// <summary>Reads the profile of the signed-in caller.</summary>
public sealed record GetProfileQuery : IRequest<Result<ProfileDto>>;
