using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261206224802_AddEnabledLlmModels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string[]>(
            name: "enabled_llm_model_ids",
            table: "tenants",
            type: "text[]",
            nullable: false,
            defaultValueSql: "'{}'");

        migrationBuilder.Sql(
            "UPDATE tenants SET enabled_llm_model_ids = ARRAY[default_llm_model_id] WHERE default_llm_model_id IS NOT NULL;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "enabled_llm_model_ids",
            table: "tenants");
    }
}
