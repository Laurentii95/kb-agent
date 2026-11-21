namespace Backend.Application.Common;

/// <summary>The MediatR license, a secret read from configuration.</summary>
public sealed class MediatROptions
{
    public const string SectionName = "MediatR";

    /// <summary>The license key; required in production only, where a missing key stops startup.</summary>
    public string? LicenseKey { get; init; }
}
