namespace Backend.Application.Common.Abstractions;

/// <summary>The version of the running build.</summary>
public interface IAppVersion
{
    /// <summary>The product version with the commit it was built from as SemVer build metadata.</summary>
    string Version { get; }
}
