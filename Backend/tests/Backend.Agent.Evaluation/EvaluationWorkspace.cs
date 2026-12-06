using Backend.Application.Common.Abstractions;
using Backend.Application.Documents.IngestDocument;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Domain.Llm;
using Backend.Testing;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Agent.Evaluation;

/// <summary>
/// Prepares the tenant of the evaluation: the key and the model of the agent, and a collection of the owner, created as the
/// use case creates it, with the corpus ingested as uploads are.
/// </summary>
internal sealed class EvaluationWorkspace
{
    private const string CollectionName = "Evaluation corpus";

    private readonly IAppDbContext _dbContext;

    private readonly ILlmKeyProtector _keyProtector;

    private readonly IObjectStorage _objectStorage;

    private readonly IRequestHandler<IngestDocumentCommand> _ingestion;

    private readonly TestUser _owner;

    private readonly TimeProvider _timeProvider;

    private readonly EvaluationOptions _options;

    public EvaluationWorkspace(
        IAppDbContext dbContext,
        ILlmKeyProtector keyProtector,
        IObjectStorage objectStorage,
        IRequestHandler<IngestDocumentCommand> ingestion,
        TestUser owner,
        TimeProvider timeProvider,
        IOptions<EvaluationOptions> options)
    {
        _dbContext = dbContext;
        _keyProtector = keyProtector;
        _objectStorage = objectStorage;
        _ingestion = ingestion;
        _owner = owner;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    /// <summary>Stores the key and the default model of the tenant, then uploads and ingests every document of the corpus.</summary>
    /// <param name="corpus">The documents of the corpus.</param>
    /// <param name="cancellationToken">Cancels the preparation.</param>
    /// <returns>A task completed once every document is ready.</returns>
    public async Task PrepareAsync(IReadOnlyList<CorpusDocument> corpus, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var apiKey = _options.AnthropicApiKey;
        _dbContext.TenantLlmKeys.Add(TenantLlmKey.Create(
            _owner.ActiveTenantId, LlmProvider.Anthropic, _keyProtector.Protect(apiKey), apiKey[^TenantLlmKey.SuffixLength..], now));
        var tenant = await _dbContext.Tenants.SingleAsync(cancellationToken);
        tenant.ChangeLlmModels([_options.ModelId], _options.ModelId);
        var collection = Collection.Create(_owner.ActiveTenantId, CollectionName, null, _owner.Id, now);
        _dbContext.Collections.Add(collection);
        _dbContext.CollectionGrants.Add(CollectionGrant.ForUser(collection, _owner.Id, GrantLevel.Manager, now));

        List<Document> documents = [];
        foreach (var file in corpus)
        {
            var document = Document.Create(
                _owner.ActiveTenantId, collection.Id, file.Name, file.Format, file.Content.Length, _owner.Id, now);
            await _objectStorage.PutAsync(
                document.StorageKey, new MemoryStream(file.Content, writable: false), DocumentFormats.ContentTypeOf(file.Format), cancellationToken);
            _dbContext.Documents.Add(document);
            documents.Add(document);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        foreach (var document in documents)
        {
            await IngestAsync(document, cancellationToken);
        }
    }

    private async Task IngestAsync(Document document, CancellationToken cancellationToken)
    {
        await _ingestion.Handle(new IngestDocumentCommand(_owner.ActiveTenantId, document.Id), cancellationToken);
        if (document.Status is not DocumentStatus.Ready)
        {
            throw new InvalidOperationException(
                $"The corpus document {document.Name} could not be ingested: {document.FailureReason?.ToString() ?? document.Status.ToString()}.");
        }
    }
}
