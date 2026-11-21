using System.Diagnostics;

namespace Backend.Application.Common.Behaviors;

/// <summary>The source of the spans of the use cases.</summary>
internal static class ApplicationActivitySource
{
    /// <summary>The shared activity source, named after this project.</summary>
    public static readonly ActivitySource Instance = new("Backend.Application");
}
