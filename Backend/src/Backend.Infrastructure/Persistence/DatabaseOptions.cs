using System.ComponentModel.DataAnnotations;

namespace Backend.Infrastructure.Persistence;

/// <summary>The connection to the application database.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";

    /// <summary>The connection string of the application role, which reads and writes data and owns nothing.</summary>
    [Required]
    public string Default { get; init; } = default!;
}
