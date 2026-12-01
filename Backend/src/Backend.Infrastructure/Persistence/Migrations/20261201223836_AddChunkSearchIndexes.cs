using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201223836_AddChunkSearchIndexes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("CREATE INDEX ix_document_chunks_embedding ON document_chunks USING hnsw (embedding vector_cosine_ops);");
        migrationBuilder.Sql("CREATE INDEX ix_document_chunks_search_vector ON document_chunks USING gin (search_vector);");
        migrationBuilder.Sql(
            """
            DO $$
            BEGIN
                EXECUTE format('ALTER DATABASE %I SET hnsw.iterative_scan = relaxed_order', current_database());
            END
            $$;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DO $$
            BEGIN
                EXECUTE format('ALTER DATABASE %I RESET hnsw.iterative_scan', current_database());
            END
            $$;
            """);
        migrationBuilder.Sql("DROP INDEX ix_document_chunks_search_vector;");
        migrationBuilder.Sql("DROP INDEX ix_document_chunks_embedding;");
    }
}
