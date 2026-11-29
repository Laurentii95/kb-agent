using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261129173722_AddCollections : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "collections",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                created_by = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_collections", x => x.id);
                table.ForeignKey(
                    name: "fk_collections_tenants_tenant_id",
                    column: x => x.tenant_id,
                    principalTable: "tenants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "collection_grants",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                collection_id = table.Column<Guid>(type: "uuid", nullable: false),
                principal_type = table.Column<short>(type: "smallint", nullable: false),
                principal_id = table.Column<Guid>(type: "uuid", nullable: false),
                level = table.Column<short>(type: "smallint", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_collection_grants", x => x.id);
                table.ForeignKey(
                    name: "fk_collection_grants_collections_collection_id",
                    column: x => x.collection_id,
                    principalTable: "collections",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_collection_grants_collection_id_principal_type_principal_id",
            table: "collection_grants",
            columns: new[] { "collection_id", "principal_type", "principal_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_collection_grants_tenant_id_principal_type_principal_id",
            table: "collection_grants",
            columns: new[] { "tenant_id", "principal_type", "principal_id" });

        migrationBuilder.CreateIndex(
            name: "ix_collections_tenant_id",
            table: "collections",
            column: "tenant_id");

        migrationBuilder.Sql("CREATE UNIQUE INDEX ix_collections_tenant_id_lower_name ON collections (tenant_id, lower(name));");

        migrationBuilder.EnableTenantRowLevelSecurity("collections");
        migrationBuilder.EnableTenantRowLevelSecurity("collection_grants");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "collection_grants");

        migrationBuilder.DropTable(
            name: "collections");
    }
}
