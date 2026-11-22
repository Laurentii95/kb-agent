using Microsoft.EntityFrameworkCore.Migrations;

namespace Backend.Infrastructure.Persistence;

/// <summary>Migration operations that restrict the rows of a table to the active tenant of the connection.</summary>
internal static class RowLevelSecurityMigrationExtensions
{
    private const string ActiveTenant = $"NULLIF(current_setting('{TenantSessionInterceptor.TenantSetting}', true), '')::uuid";

    private const string TenantIdColumn = "tenant_id";

    /// <summary>Lets the application role read and write only the rows of the active tenant.</summary>
    /// <param name="migrationBuilder">The migration being built.</param>
    /// <param name="table">The tenant-owned table.</param>
    /// <param name="tenantColumn">The column holding the owning tenant.</param>
    public static void EnableTenantRowLevelSecurity(
        this MigrationBuilder migrationBuilder, string table, string tenantColumn = TenantIdColumn)
    {
        migrationBuilder.Sql($"ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;");
        migrationBuilder.Sql(
            $"CREATE POLICY tenant_isolation ON {table} USING ({tenantColumn} = {ActiveTenant}) WITH CHECK ({tenantColumn} = {ActiveTenant});");
    }

    /// <summary>Gives the application role read and write access to every table and sequence the migrations role creates from now on.</summary>
    /// <param name="migrationBuilder">The migration being built.</param>
    public static void GrantDataAccessToApplicationRole(this MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            $"ALTER DEFAULT PRIVILEGES FOR ROLE {DatabaseRoles.Migrations} IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO {DatabaseRoles.Application};");
        migrationBuilder.Sql(
            $"ALTER DEFAULT PRIVILEGES FOR ROLE {DatabaseRoles.Migrations} IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO {DatabaseRoles.Application};");
    }

    /// <summary>Withdraws the default access of the application role granted by <see cref="GrantDataAccessToApplicationRole"/>.</summary>
    /// <param name="migrationBuilder">The migration being built.</param>
    public static void RevokeDataAccessFromApplicationRole(this MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            $"ALTER DEFAULT PRIVILEGES FOR ROLE {DatabaseRoles.Migrations} IN SCHEMA public REVOKE SELECT, INSERT, UPDATE, DELETE ON TABLES FROM {DatabaseRoles.Application};");
        migrationBuilder.Sql(
            $"ALTER DEFAULT PRIVILEGES FOR ROLE {DatabaseRoles.Migrations} IN SCHEMA public REVOKE USAGE, SELECT ON SEQUENCES FROM {DatabaseRoles.Application};");
    }
}
