using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261123222528_AddAuditEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "audit_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_type = table.Column<short>(type: "smallint", nullable: false),
                actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                action = table.Column<short>(type: "smallint", nullable: false),
                entity_type = table.Column<short>(type: "smallint", nullable: false),
                entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                metadata = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                trace_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_events", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_audit_events_tenant_id_occurred_at",
            table: "audit_events",
            columns: new[] { "tenant_id", "occurred_at" });

        migrationBuilder.EnableTenantRowLevelSecurity("audit_events");
        migrationBuilder.Sql($"REVOKE UPDATE ON audit_events FROM {DatabaseRoles.Application};");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "audit_events");
    }
}
