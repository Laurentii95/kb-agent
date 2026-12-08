using Microsoft.EntityFrameworkCore.Migrations;

namespace Backend.Infrastructure.Persistence;

/// <summary>Migration operations that restrict the rows of a table to the active tenant of the connection.</summary>
internal static class RowLevelSecurityMigrationExtensions
{
    private const string ActiveTenant = $"NULLIF(current_setting('{TenantSessionInterceptor.TenantSetting}', true), '')::uuid";

    private const string CurrentUser = $"NULLIF(current_setting('{TenantSessionInterceptor.UserSetting}', true), '')::uuid";

    private const string TenantIdColumn = "tenant_id";

    private const string UserIdColumn = "user_id";

    private const string OwnRowsPolicy = "own_rows";

    private const string MemberTenantsPolicy = "member_tenants";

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

    /// <summary>Lets the application role also read the rows of the current user, in every tenant.</summary>
    /// <param name="migrationBuilder">The migration being built.</param>
    /// <param name="table">The tenant-owned table with a column referencing the user.</param>
    public static void EnableOwnRowsRead(this MigrationBuilder migrationBuilder, string table)
        => migrationBuilder.Sql($"CREATE POLICY {OwnRowsPolicy} ON {table} FOR SELECT USING ({UserIdColumn} = {CurrentUser});");

    /// <summary>Withdraws the read access granted by <see cref="EnableOwnRowsRead"/>.</summary>
    /// <param name="migrationBuilder">The migration being built.</param>
    /// <param name="table">The table the access was granted on.</param>
    public static void DisableOwnRowsRead(this MigrationBuilder migrationBuilder, string table)
        => migrationBuilder.Sql($"DROP POLICY {OwnRowsPolicy} ON {table};");

    /// <summary>Lets the application role also read the tenants the current user is a member of.</summary>
    /// <param name="migrationBuilder">The migration being built.</param>
    public static void EnableMemberTenantsRead(this MigrationBuilder migrationBuilder)
        => migrationBuilder.Sql(
            $"CREATE POLICY {MemberTenantsPolicy} ON tenants FOR SELECT USING (EXISTS (SELECT 1 FROM memberships WHERE memberships.tenant_id = tenants.id AND memberships.{UserIdColumn} = {CurrentUser}));");

    /// <summary>Withdraws the read access granted by <see cref="EnableMemberTenantsRead"/>.</summary>
    /// <param name="migrationBuilder">The migration being built.</param>
    public static void DisableMemberTenantsRead(this MigrationBuilder migrationBuilder)
        => migrationBuilder.Sql($"DROP POLICY {MemberTenantsPolicy} ON tenants;");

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
