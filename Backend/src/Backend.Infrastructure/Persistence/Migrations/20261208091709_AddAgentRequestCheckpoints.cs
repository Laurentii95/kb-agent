using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261208091709_AddAgentRequestCheckpoints : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "agent_request_checkpoints",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                agent_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                protected_state = table.Column<string>(type: "text", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_agent_request_checkpoints", x => x.id);
                table.ForeignKey(
                    name: "fk_agent_request_checkpoints_agent_requests_agent_request_id",
                    column: x => x.agent_request_id,
                    principalTable: "agent_requests",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_agent_request_checkpoints_agent_request_id",
            table: "agent_request_checkpoints",
            column: "agent_request_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_agent_request_checkpoints_tenant_id_expires_at",
            table: "agent_request_checkpoints",
            columns: new[] { "tenant_id", "expires_at" });

        migrationBuilder.EnableTenantRowLevelSecurity("agent_request_checkpoints");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "agent_request_checkpoints");
    }
}
