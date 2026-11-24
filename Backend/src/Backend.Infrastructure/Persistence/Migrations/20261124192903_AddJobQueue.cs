using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261124192903_AddJobQueue : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "jobs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                payload = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                status = table.Column<short>(type: "smallint", nullable: false),
                attempts = table.Column<int>(type: "integer", nullable: false),
                run_after = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                trace_parent = table.Column<string>(type: "character varying(55)", maxLength: 55, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_jobs", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_jobs_status_run_after",
            table: "jobs",
            columns: new[] { "status", "run_after" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "jobs");
    }
}
