using Backend.Application.Common.Abstractions;
using MediatR;

namespace Backend.Application.Info.GetInfo;

/// <summary>Returns the information about the running build.</summary>
public sealed class GetInfoHandler : IRequestHandler<GetInfoQuery, InfoDto>
{
    private readonly IAppVersion _appVersion;

    /// <summary>Creates the handler.</summary>
    /// <param name="appVersion">The version of the running build.</param>
    public GetInfoHandler(IAppVersion appVersion) => _appVersion = appVersion;

    /// <summary>Returns the information about the running build.</summary>
    /// <param name="request">The query.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The version of the running build.</returns>
    public Task<InfoDto> Handle(GetInfoQuery request, CancellationToken cancellationToken)
        => Task.FromResult(new InfoDto(_appVersion.Version));
}
