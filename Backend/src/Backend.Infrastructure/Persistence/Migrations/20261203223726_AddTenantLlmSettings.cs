using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261203223726_AddTenantLlmSettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "default_llm_model_id",
            table: "tenants",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "tenant_llm_keys",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                provider = table.Column<short>(type: "smallint", nullable: false),
                protected_key = table.Column<string>(type: "text", nullable: false),
                key_suffix = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tenant_llm_keys", x => x.id);
                table.ForeignKey(
                    name: "fk_tenant_llm_keys_tenants_tenant_id",
                    column: x => x.tenant_id,
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_tenant_llm_keys_tenant_id_provider",
            table: "tenant_llm_keys",
            columns: new[] { "tenant_id", "provider" },
            unique: true);

        migrationBuilder.EnableTenantRowLevelSecurity("tenant_llm_keys");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tenant_llm_keys");

        migrationBuilder.DropColumn(
            name: "default_llm_model_id",
            table: "tenants");
    }
}
