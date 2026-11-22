namespace Backend.Infrastructure.Persistence;

/// <summary>The Postgres roles of the application database.</summary>
public static class DatabaseRoles
{
    /// <summary>Owns the schema; used only to apply migrations.</summary>
    public const string Migrations = "migrations";

    /// <summary>Reads and writes data and owns nothing, so Row-Level Security always applies to it.</summary>
    public const string Application = "application";
}
