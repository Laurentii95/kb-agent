using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261129210706_AddDocumentChunks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<short>(
            name: "failure_reason",
            table: "documents",
            type: "smallint",
            nullable: true);

        migrationBuilder.AddColumn<short>(
            name: "language",
            table: "documents",
            type: "smallint",
            nullable: true);

        migrationBuilder.Sql(
            """
            CREATE TABLE document_chunks (
                id uuid NOT NULL,
                tenant_id uuid NOT NULL,
                document_id uuid NOT NULL,
                ordinal integer NOT NULL,
                page integer NULL,
                content text NOT NULL,
                search_vector tsvector NOT NULL,
                embedding vector(1024) NOT NULL,
                embedding_model character varying(100) NOT NULL,
                CONSTRAINT pk_document_chunks PRIMARY KEY (id),
                CONSTRAINT fk_document_chunks_tenants_tenant_id FOREIGN KEY (tenant_id) REFERENCES tenants (id) ON DELETE CASCADE,
                CONSTRAINT fk_document_chunks_documents_document_id FOREIGN KEY (document_id) REFERENCES documents (id) ON DELETE CASCADE
            );
            """);
        migrationBuilder.Sql("CREATE UNIQUE INDEX ix_document_chunks_document_id_ordinal ON document_chunks (document_id, ordinal);");
        migrationBuilder.Sql("CREATE INDEX ix_document_chunks_tenant_id ON document_chunks (tenant_id);");
        migrationBuilder.EnableTenantRowLevelSecurity("document_chunks");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE document_chunks;");

        migrationBuilder.DropColumn(
            name: "failure_reason",
            table: "documents");

        migrationBuilder.DropColumn(
            name: "language",
            table: "documents");
    }
}
