using MediatR;

namespace Backend.Application.Info.GetInfo;

/// <summary>Reads the information about the running build.</summary>
public sealed record GetInfoQuery : IRequest<InfoDto>;
