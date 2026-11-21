namespace Backend.Application.Info.GetInfo;

/// <summary>Information about the running build.</summary>
/// <param name="Version">The product version with the commit it was built from as SemVer build metadata.</param>
public sealed record InfoDto(string Version);
