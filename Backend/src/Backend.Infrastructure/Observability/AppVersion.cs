using System.Reflection;
using Backend.Application.Common.Abstractions;

namespace Backend.Infrastructure.Observability;

/// <summary>The version of the running build, read once when the process starts.</summary>
public sealed class AppVersion : IAppVersion
{
    /// <summary>The product version with the commit it was built from as SemVer build metadata.</summary>
    public string Version { get; } = ReadVersion();

    private static string ReadVersion()
        => typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? throw new InvalidOperationException("The assembly has no informational version.");
}
