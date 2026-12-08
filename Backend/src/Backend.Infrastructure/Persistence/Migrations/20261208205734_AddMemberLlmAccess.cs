using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261208205734_AddMemberLlmAccess : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "member_llm_access",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                membership_id = table.Column<Guid>(type: "uuid", nullable: false),
                all_models = table.Column<bool>(type: "boolean", nullable: false),
                providers = table.Column<short[]>(type: "smallint[]", nullable: false),
                categories = table.Column<short[]>(type: "smallint[]", nullable: false),
                model_ids = table.Column<string[]>(type: "text[]", nullable: false),
                monthly_usage_limit_usd = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_member_llm_access", x => x.id);
                table.ForeignKey(
                    name: "fk_member_llm_access_memberships_membership_id",
                    column: x => x.membership_id,
                    principalTable: "memberships",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_member_llm_access_tenants_tenant_id",
                    column: x => x.tenant_id,
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "member_monthly_usages",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                membership_id = table.Column<Guid>(type: "uuid", nullable: false),
                month = table.Column<DateOnly>(type: "date", nullable: false),
                cost_usd = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_member_monthly_usages", x => x.id);
                table.ForeignKey(
                    name: "fk_member_monthly_usages_memberships_membership_id",
                    column: x => x.membership_id,
                    principalTable: "memberships",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_member_monthly_usages_tenants_tenant_id",
                    column: x => x.tenant_id,
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_member_llm_access_membership_id",
            table: "member_llm_access",
            column: "membership_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_member_llm_access_tenant_id",
            table: "member_llm_access",
            column: "tenant_id");

        migrationBuilder.CreateIndex(
            name: "ix_member_monthly_usages_membership_id_month",
            table: "member_monthly_usages",
            columns: new[] { "membership_id", "month" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_member_monthly_usages_tenant_id",
            table: "member_monthly_usages",
            column: "tenant_id");

        migrationBuilder.EnableTenantRowLevelSecurity("member_llm_access");
        migrationBuilder.EnableTenantRowLevelSecurity("member_monthly_usages");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "member_llm_access");

        migrationBuilder.DropTable(
            name: "member_monthly_usages");
    }
}
