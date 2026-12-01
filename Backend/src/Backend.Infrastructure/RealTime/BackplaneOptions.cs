using System.ComponentModel.DataAnnotations;

namespace Backend.Infrastructure.RealTime;

/// <summary>The connection to the Valkey server that carries real-time messages between the processes.</summary>
public sealed class BackplaneOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>The connection string of the Valkey server.</summary>
    [Required]
    public string Valkey { get; init; } = default!;
}
