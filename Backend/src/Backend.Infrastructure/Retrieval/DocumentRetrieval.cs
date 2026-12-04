using Backend.Application.Collections;
using Backend.Application.Common.Abstractions;
using Backend.Application.Documents;
using Backend.Application.Documents.Retrieval;
using Backend.Domain.Documents;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Pgvector;

namespace Backend.Infrastructure.Retrieval;

/// <summary>Searches the chunks of the documents in the application database, by meaning and by words, within the collections the caller can read.</summary>
public sealed class DocumentRetrieval : IDocumentRetrieval
{
    private const string SearchSql =
        """
        WITH readable AS (
            SELECT id, name, language
            FROM documents
            WHERE tenant_id = @tenant_id AND collection_id = ANY(@collection_ids) AND status = @ready
        ),
        queries AS (
            SELECT configured.language, websearch_to_tsquery(configured.configuration::regconfig, @text) AS query
            FROM unnest(@languages, @configurations) AS configured(language, configuration)
        ),
        semantic AS (
            SELECT id, row_number() OVER (ORDER BY distance, id) AS rank
            FROM (
                SELECT chunk.id, chunk.embedding <=> @embedding AS distance
                FROM document_chunks chunk
                WHERE chunk.tenant_id = @tenant_id
                  AND chunk.embedding_model = @embedding_model
                  AND chunk.document_id IN (SELECT id FROM readable)
                ORDER BY chunk.embedding <=> @embedding
                LIMIT @candidates
            ) nearest
        ),
        lexical AS (
            SELECT id, row_number() OVER (ORDER BY score DESC, id) AS rank
            FROM (
                SELECT chunk.id, ts_rank_cd(chunk.search_vector, queries.query) AS score
                FROM document_chunks chunk
                JOIN readable ON readable.id = chunk.document_id
                JOIN queries ON queries.language = readable.language
                WHERE chunk.tenant_id = @tenant_id
                  AND chunk.embedding_model = @embedding_model
                  AND chunk.search_vector @@ queries.query
                ORDER BY score DESC, chunk.id
                LIMIT @candidates
            ) matching
        )
        SELECT readable.id AS document_id, readable.name AS document_name,
               chunk.ordinal, chunk.page, chunk.content
        FROM semantic
        FULL JOIN lexical ON lexical.id = semantic.id
        JOIN document_chunks chunk ON chunk.id = COALESCE(semantic.id, lexical.id)
        JOIN readable ON readable.id = chunk.document_id
        ORDER BY COALESCE(1.0 / (@rank_fusion_constant + semantic.rank), 0)
                 + COALESCE(1.0 / (@rank_fusion_constant + lexical.rank), 0) DESC,
                 chunk.id
        LIMIT @limit
        """;

    private const string ChunkCountSql =
        """
        SELECT count(*)::int AS "Value"
        FROM document_chunks
        WHERE tenant_id = @tenant_id AND document_id = @document_id
        """;

    private const string ReadSql =
        """
        SELECT ordinal, page, content
        FROM document_chunks
        WHERE tenant_id = @tenant_id AND document_id = @document_id AND ordinal >= @first AND ordinal < @end
        ORDER BY ordinal
        """;

    private static readonly DocumentLanguage[] Languages = Enum.GetValues<DocumentLanguage>();

    private static readonly string[] Configurations = Languages.Select(TextSearchConfigurations.Of).ToArray();

    private readonly AppDbContext _dbContext;

    private readonly IEmbeddingProvider _embeddingProvider;

    private readonly RetrievalOptions _options;

    public DocumentRetrieval(AppDbContext dbContext, IEmbeddingProvider embeddingProvider, IOptions<RetrievalOptions> options)
    {
        _dbContext = dbContext;
        _embeddingProvider = embeddingProvider;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<ChunkHit>> SearchAsync(ICurrentUser user, SearchQuery query, CancellationToken cancellationToken)
    {
        if (user is not { UserId: { } userId, TenantId: { } tenantId })
        {
            return [];
        }

        var collectionIds = await ReadableCollectionIdsAsync(userId, query.CollectionIds, cancellationToken);
        if (collectionIds.Length == 0)
        {
            return [];
        }

        var embeddings = await _embeddingProvider.EmbedAsync([query.Text], cancellationToken);
        return await _dbContext.Database
            .SqlQueryRaw<ChunkHit>(
                SearchSql,
                new NpgsqlParameter<Guid>("tenant_id", tenantId),
                new NpgsqlParameter<Guid[]>("collection_ids", collectionIds),
                new NpgsqlParameter<short>("ready", (short)DocumentStatus.Ready),
                new NpgsqlParameter<string>("text", query.Text),
                new NpgsqlParameter<short[]>("languages", Languages.Select(language => (short)language).ToArray()),
                new NpgsqlParameter<string[]>("configurations", Configurations),
                new NpgsqlParameter<Vector>("embedding", new Vector(embeddings[0])),
                new NpgsqlParameter<string>("embedding_model", _embeddingProvider.Model),
                new NpgsqlParameter<int>("candidates", _options.CandidatesPerSearch),
                new NpgsqlParameter<int>("rank_fusion_constant", _options.RankFusionConstant),
                new NpgsqlParameter<int>("limit", Math.Clamp(query.Limit ?? _options.DefaultLimit, 1, _options.MaxLimit)))
            .ToListAsync(cancellationToken);
    }

    public async Task<DocumentRange?> ReadAsync(
        ICurrentUser user, Guid documentId, ChunkRange range, CancellationToken cancellationToken)
    {
        if (user is not { UserId: { } userId, TenantId: { } tenantId })
        {
            return null;
        }

        var name = await _dbContext.ReadableDocumentsBy(userId)
            .Where(readable => readable.Document.Id == documentId && readable.Document.Status == DocumentStatus.Ready)
            .Select(readable => readable.Document.Name)
            .FirstOrDefaultAsync(cancellationToken);
        if (name is null)
        {
            return null;
        }

        var first = Math.Max(range.First, 0);
        var count = Math.Clamp(range.Count, 0, _options.MaxReadChunks);
        var chunkCount = await _dbContext.Database
            .SqlQueryRaw<int>(
                ChunkCountSql,
                new NpgsqlParameter<Guid>("tenant_id", tenantId),
                new NpgsqlParameter<Guid>("document_id", documentId))
            .SingleAsync(cancellationToken);
        var chunks = await _dbContext.Database
            .SqlQueryRaw<DocumentChunkText>(
                ReadSql,
                new NpgsqlParameter<Guid>("tenant_id", tenantId),
                new NpgsqlParameter<Guid>("document_id", documentId),
                new NpgsqlParameter<int>("first", first),
                new NpgsqlParameter<long>("end", (long)first + count))
            .ToListAsync(cancellationToken);
        return new DocumentRange { DocumentId = documentId, DocumentName = name, ChunkCount = chunkCount, Chunks = chunks };
    }

    private async Task<Guid[]> ReadableCollectionIdsAsync(
        Guid userId, IReadOnlyList<Guid>? requested, CancellationToken cancellationToken)
    {
        var readable = _dbContext.ReadableBy(userId).Select(candidate => candidate.Collection.Id);
        if (requested is not null)
        {
            readable = readable.Where(collectionId => requested.Contains(collectionId));
        }

        return await readable.ToArrayAsync(cancellationToken);
    }
}
