using System.Text.Json;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Npgsql;
using Xunit;

namespace Backend.Testing;

/// <summary>Reads what the use cases stored, as the schema owner, which neither the query filters nor Row-Level Security limit.</summary>
public sealed class DatabaseRecords
{
    private readonly PostgresFixture _postgres;

    public DatabaseRecords(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    /// <summary>Reads the memberships of a user, in every tenant.</summary>
    /// <param name="userId">The user.</param>
    /// <returns>The tenant, its name and the role of the user, for every membership.</returns>
    public Task<List<(Guid TenantId, string TenantName, TenantRole Role)>> MembershipsOfAsync(Guid userId) =>
        ReadAsync(
            "SELECT t.id, t.name, m.role FROM memberships m JOIN tenants t ON t.id = m.tenant_id WHERE m.user_id = @id",
            userId,
            reader => (reader.GetGuid(0), reader.GetString(1), (TenantRole)reader.GetInt16(2)));

    /// <summary>Reads the identifiers of the memberships of a user, in every tenant.</summary>
    /// <param name="userId">The user.</param>
    /// <returns>The membership and its tenant, for every membership.</returns>
    public Task<List<(Guid MembershipId, Guid TenantId)>> MembershipIdsOfAsync(Guid userId) =>
        ReadAsync(
            "SELECT id, tenant_id FROM memberships WHERE user_id = @id",
            userId,
            reader => (reader.GetGuid(0), reader.GetGuid(1)));

    /// <summary>Reads an invitation, whoever can see it.</summary>
    /// <param name="invitationId">The invitation.</param>
    /// <returns>The address, the role, the stored token hash and the acceptance and revocation times, or nothing when the invitation does not exist.</returns>
    public Task<List<(string Email, TenantRole Role, string TokenHash, DateTimeOffset? AcceptedAt, DateTimeOffset? RevokedAt)>> InvitationAsync(Guid invitationId) =>
        ReadAsync(
            "SELECT email, role, token_hash, accepted_at, revoked_at FROM tenant_invitations WHERE id = @id",
            invitationId,
            reader => (reader.GetString(0), (TenantRole)reader.GetInt16(1), reader.GetString(2),
                reader.IsDBNull(3) ? (DateTimeOffset?)null : reader.GetFieldValue<DateTimeOffset>(3),
                reader.IsDBNull(4) ? (DateTimeOffset?)null : reader.GetFieldValue<DateTimeOffset>(4)));

    /// <summary>Reads the audit trail of a tenant.</summary>
    /// <param name="tenantId">The tenant.</param>
    /// <returns>The action and actor of every event, oldest first.</returns>
    public Task<List<(AuditAction Action, AuditActorType ActorType, Guid? ActorId)>> AuditEventsOfAsync(Guid tenantId) =>
        ReadAsync(
            "SELECT action, actor_type, actor_id FROM audit_events WHERE tenant_id = @id ORDER BY occurred_at, id",
            tenantId,
            reader => ((AuditAction)reader.GetInt16(0), (AuditActorType)reader.GetInt16(1), reader.IsDBNull(2) ? (Guid?)null : reader.GetGuid(2)));

    /// <summary>Reads the provider keys of a tenant.</summary>
    /// <param name="tenantId">The tenant.</param>
    /// <returns>The provider, the stored key and its suffix in clear, for every key.</returns>
    public Task<List<(LlmProvider Provider, string ProtectedKey, string KeySuffix)>> LlmKeysOfAsync(Guid tenantId) =>
        ReadAsync(
            "SELECT provider, protected_key, key_suffix FROM tenant_llm_keys WHERE tenant_id = @id ORDER BY provider",
            tenantId,
            reader => ((LlmProvider)reader.GetInt16(0), reader.GetString(1), reader.GetString(2)));

    /// <summary>Reads the default model of a tenant.</summary>
    /// <param name="tenantId">The tenant.</param>
    /// <returns>The catalog id of the default model, null when none is set.</returns>
    public Task<List<string?>> DefaultLlmModelOfAsync(Guid tenantId) =>
        ReadAsync(
            "SELECT default_llm_model_id FROM tenants WHERE id = @id",
            tenantId,
            reader => reader.IsDBNull(0) ? null : reader.GetString(0));

    /// <summary>Reads the enabled models of a tenant.</summary>
    /// <param name="tenantId">The tenant.</param>
    /// <returns>The catalog ids of the enabled models, in alphabetical order.</returns>
    public async Task<List<string>> EnabledLlmModelsOfAsync(Guid tenantId) =>
        (await ReadAsync(
            "SELECT unnest(enabled_llm_model_ids) AS model_id FROM tenants WHERE id = @id ORDER BY model_id",
            tenantId,
            reader => reader.GetString(0)));

    /// <summary>Reads the grants on a collection.</summary>
    /// <param name="collectionId">The collection.</param>
    /// <returns>The principal and the level of every grant.</returns>
    public Task<List<(PrincipalType PrincipalType, Guid PrincipalId, GrantLevel Level)>> GrantsOnAsync(Guid collectionId) =>
        ReadAsync(
            "SELECT principal_type, principal_id, level FROM collection_grants WHERE collection_id = @id ORDER BY created_at, id",
            collectionId,
            reader => ((PrincipalType)reader.GetInt16(0), reader.GetGuid(1), (GrantLevel)reader.GetInt16(2)));

    /// <summary>Reads the name and the description of a collection, whoever can see it.</summary>
    /// <param name="collectionId">The collection.</param>
    /// <returns>The name and the description, or nothing when the collection does not exist.</returns>
    public Task<List<(string Name, string? Description)>> CollectionAsync(Guid collectionId) =>
        ReadAsync(
            "SELECT name, description FROM collections WHERE id = @id",
            collectionId,
            reader => (reader.GetString(0), reader.IsDBNull(1) ? (string?)null : reader.GetString(1)));

    /// <summary>Reads a document, whoever can see it.</summary>
    /// <param name="documentId">The document.</param>
    /// <returns>The name, the status and the key of the file, or nothing when the document does not exist.</returns>
    public Task<List<(string Name, DocumentStatus Status, string StorageKey)>> DocumentAsync(Guid documentId) =>
        ReadAsync(
            "SELECT name, status, storage_key FROM documents WHERE id = @id",
            documentId,
            reader => (reader.GetString(0), (DocumentStatus)reader.GetInt16(1), reader.GetString(2)));

    /// <summary>Reads the state of the ingestion of a document, whoever can see it.</summary>
    /// <param name="documentId">The document.</param>
    /// <returns>The status, the detected language and the failure reason, or nothing when the document does not exist.</returns>
    public Task<List<(DocumentStatus Status, DocumentLanguage? Language, DocumentFailureReason? FailureReason)>> IngestionOfAsync(Guid documentId) =>
        ReadAsync(
            "SELECT status, language, failure_reason FROM documents WHERE id = @id",
            documentId,
            reader => ((DocumentStatus)reader.GetInt16(0),
                reader.IsDBNull(1) ? (DocumentLanguage?)null : (DocumentLanguage)reader.GetInt16(1),
                reader.IsDBNull(2) ? (DocumentFailureReason?)null : (DocumentFailureReason)reader.GetInt16(2)));

    /// <summary>Reads the ingestion jobs queued for a document.</summary>
    /// <param name="documentId">The document.</param>
    /// <returns>The tenant of every queued ingestion job of the document.</returns>
    public Task<List<Guid>> QueuedIngestionsOfAsync(Guid documentId) =>
        ReadAsync(
            "SELECT (payload->>'TenantId')::uuid FROM jobs WHERE type = 'IngestDocument' AND (payload->>'DocumentId')::uuid = @id",
            documentId,
            reader => reader.GetGuid(0));

    /// <summary>Reads the chunks of a document, whoever can see them.</summary>
    /// <param name="documentId">The document.</param>
    /// <returns>The ordinal, the page, the text, the embedding model and the number of dimensions of every chunk, in reading order.</returns>
    public Task<List<(int Ordinal, int? Page, string Content, string EmbeddingModel, int Dimensions)>> ChunksOfAsync(Guid documentId) =>
        ReadAsync(
            "SELECT ordinal, page, content, embedding_model, vector_dims(embedding) FROM document_chunks WHERE document_id = @id ORDER BY ordinal",
            documentId,
            reader => (reader.GetInt32(0), reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1), reader.GetString(2), reader.GetString(3), reader.GetInt32(4)));

    /// <summary>Counts the chunks of a document whose words match a search, as the full-text search of their language sees them.</summary>
    /// <param name="documentId">The document.</param>
    /// <param name="configuration">The text search configuration the search is parsed with.</param>
    /// <param name="search">The words to search.</param>
    /// <returns>The number of matching chunks.</returns>
    public async Task<int> CountMatchingChunksAsync(Guid documentId, string configuration, string search)
    {
        var counts = await ReadAsync(
            "SELECT count(*)::int FROM document_chunks WHERE document_id = @id AND search_vector @@ plainto_tsquery(@configuration::regconfig, @search)",
            documentId,
            reader => reader.GetInt32(0),
            ("configuration", configuration),
            ("search", search));
        return counts.Single();
    }

    /// <summary>Reads the emails queued for a recipient.</summary>
    /// <param name="recipient">The address of the recipient.</param>
    /// <returns>The subject and the link of every queued email, oldest first.</returns>
    public Task<List<(string Subject, Uri Link)>> QueuedEmailsToAsync(string recipient) =>
        ReadAsync(
            "SELECT payload FROM jobs WHERE type = 'SendEmail' AND payload->>'Recipient' = @id ORDER BY created_at, id",
            recipient,
            reader => ReadEmail(JsonDocument.Parse(reader.GetString(0)).RootElement));

    /// <summary>Reads the tokens Identity stores for a user, such as the authenticator key and the recovery codes.</summary>
    /// <param name="userId">The user.</param>
    /// <returns>The name and the stored value of every token.</returns>
    public Task<List<(string Name, string Value)>> UserTokensOfAsync(Guid userId) =>
        ReadAsync(
            "SELECT name, value FROM user_tokens WHERE user_id = @id ORDER BY name",
            userId,
            reader => (reader.GetString(0), reader.GetString(1)));

    private static (string Subject, Uri Link) ReadEmail(JsonElement payload)
    {
        var content = payload.GetProperty("Content");
        return (content.GetProperty("Subject").GetString() ?? string.Empty,
            new Uri(content.GetProperty("Action").GetProperty("Url").GetString() ?? string.Empty));
    }

    private async Task<List<T>> ReadAsync<T, TKey>(
        string sql, TKey key, Func<NpgsqlDataReader, T> read, params (string Name, string Value)[] parameters)
        where TKey : notnull
    {
        await using var connection = new NpgsqlConnection(_postgres.MigrationsConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", key);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var values = new List<T>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            values.Add(read(reader));
        }

        return values;
    }
}
