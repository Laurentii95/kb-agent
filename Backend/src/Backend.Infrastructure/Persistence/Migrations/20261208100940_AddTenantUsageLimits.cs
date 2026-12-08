using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261208100940_AddTenantUsageLimits : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "monthly_usage_limit_usd",
            table: "tenants",
            type: "numeric(12,2)",
            precision: 12,
            scale: 2,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "tenant_monthly_usages",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                month = table.Column<DateOnly>(type: "date", nullable: false),
                cost_usd = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tenant_monthly_usages", x => x.id);
                table.ForeignKey(
                    name: "fk_tenant_monthly_usages_tenants_tenant_id",
                    column: x => x.tenant_id,
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_tenant_monthly_usages_tenant_id_month",
            table: "tenant_monthly_usages",
            columns: new[] { "tenant_id", "month" },
            unique: true);

        migrationBuilder.EnableTenantRowLevelSecurity("tenant_monthly_usages");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "tenant_monthly_usages");

        migrationBuilder.DropColumn(
            name: "monthly_usage_limit_usd",
            table: "tenants");
    }
}
