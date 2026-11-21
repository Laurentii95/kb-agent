namespace Backend.Infrastructure.Observability;

/// <summary>Where logs, traces and metrics are sent, besides the OpenTelemetry environment variables.</summary>
public sealed class ObservabilityOptions
{
    public const string SectionName = "Observability";

    /// <summary>Also exports logs over OTLP, for a local dashboard; deployed environments collect them from stdout.</summary>
    public bool ExportLogsOverOtlp { get; init; }
}
