using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261204210202_AddAgentRequests : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "agent_requests",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_type = table.Column<short>(type: "smallint", nullable: false),
                actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                model_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                status = table.Column<short>(type: "smallint", nullable: false),
                started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_agent_requests", x => x.id);
                table.ForeignKey(
                    name: "fk_agent_requests_tenants_tenant_id",
                    column: x => x.tenant_id,
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "agent_request_documents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                agent_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                document_id = table.Column<Guid>(type: "uuid", nullable: false),
                access = table.Column<short>(type: "smallint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_agent_request_documents", x => x.id);
                table.ForeignKey(
                    name: "fk_agent_request_documents_agent_requests_agent_request_id",
                    column: x => x.agent_request_id,
                    principalTable: "agent_requests",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "agent_request_steps",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                agent_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                ordinal = table.Column<int>(type: "integer", nullable: false),
                input_tokens = table.Column<long>(type: "bigint", nullable: false),
                output_tokens = table.Column<long>(type: "bigint", nullable: false),
                cache_write_tokens = table.Column<long>(type: "bigint", nullable: false),
                cache_read_tokens = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_agent_request_steps", x => x.id);
                table.ForeignKey(
                    name: "fk_agent_request_steps_agent_requests_agent_request_id",
                    column: x => x.agent_request_id,
                    principalTable: "agent_requests",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_agent_request_documents_agent_request_id_document_id_access",
            table: "agent_request_documents",
            columns: new[] { "agent_request_id", "document_id", "access" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_agent_request_steps_agent_request_id_ordinal",
            table: "agent_request_steps",
            columns: new[] { "agent_request_id", "ordinal" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_agent_requests_tenant_id_actor_type_actor_id_started_at",
            table: "agent_requests",
            columns: new[] { "tenant_id", "actor_type", "actor_id", "started_at" });

        migrationBuilder.CreateIndex(
            name: "ix_agent_requests_tenant_id_started_at",
            table: "agent_requests",
            columns: new[] { "tenant_id", "started_at" });

        migrationBuilder.EnableTenantRowLevelSecurity("agent_requests");
        migrationBuilder.EnableTenantRowLevelSecurity("agent_request_steps");
        migrationBuilder.EnableTenantRowLevelSecurity("agent_request_documents");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "agent_request_documents");

        migrationBuilder.DropTable(
            name: "agent_request_steps");

        migrationBuilder.DropTable(
            name: "agent_requests");
    }
}
