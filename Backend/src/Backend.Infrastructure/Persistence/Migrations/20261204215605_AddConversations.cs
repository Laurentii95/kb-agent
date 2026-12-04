using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261204215605_AddConversations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "conversations",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_type = table.Column<short>(type: "smallint", nullable: false),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_conversations", x => x.id);
                table.ForeignKey(
                    name: "fk_conversations_tenants_tenant_id",
                    column: x => x.tenant_id,
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "conversation_messages",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<short>(type: "smallint", nullable: false),
                content = table.Column<string>(type: "text", nullable: false),
                agent_request_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_conversation_messages", x => x.id);
                table.ForeignKey(
                    name: "fk_conversation_messages_agent_requests_agent_request_id",
                    column: x => x.agent_request_id,
                    principalTable: "agent_requests",
                    principalColumn: "id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "fk_conversation_messages_conversations_conversation_id",
                    column: x => x.conversation_id,
                    principalTable: "conversations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_conversation_messages_agent_request_id",
            table: "conversation_messages",
            column: "agent_request_id");

        migrationBuilder.CreateIndex(
            name: "ix_conversation_messages_conversation_id_created_at",
            table: "conversation_messages",
            columns: new[] { "conversation_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "ix_conversations_tenant_id_owner_type_owner_id_updated_at",
            table: "conversations",
            columns: new[] { "tenant_id", "owner_type", "owner_id", "updated_at" });

        migrationBuilder.EnableTenantRowLevelSecurity("conversations");
        migrationBuilder.EnableTenantRowLevelSecurity("conversation_messages");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "conversation_messages");

        migrationBuilder.DropTable(
            name: "conversations");
    }
}
