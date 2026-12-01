using System.Diagnostics;
using System.Diagnostics.Metrics;
using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Behaviors;
using Backend.Application.Documents.Ingestion;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Documents.IngestDocument;

/// <summary>
/// Extracts the text of a document, detects its language, splits it into chunks and stores them with their embeddings,
/// then marks the document ready; a document that cannot be ingested is marked failed with the reason. Failures outside
/// the document, such as an unavailable service, are thrown, so the job is retried. Every saved status is notified to
/// the users watching the collection.
/// </summary>
public sealed partial class IngestDocumentHandler : IRequestHandler<IngestDocumentCommand>
{
    private const string DocumentIdTag = "document.id";

    private const string ChunkCountTag = "document.chunks";

    private const string OutcomeTag = "outcome";

    private const string ReadyOutcome = "Ready";

    private static readonly Meter Meter = new("Backend.Application");

    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>(
        "ingestion.duration", unit: "s", description: "Duration of the ingestion of documents, by outcome.");

    private readonly IAppDbContext _dbContext;

    private readonly IObjectStorage _objectStorage;

    private readonly ITextExtractor _textExtractor;

    private readonly ILanguageDetector _languageDetector;

    private readonly TextChunker _textChunker;

    private readonly IEmbeddingProvider _embeddingProvider;

    private readonly IDocumentChunkStore _chunkStore;

    private readonly IDocumentStatusNotifier _statusNotifier;

    private readonly TimeProvider _timeProvider;

    private readonly ILogger<IngestDocumentHandler> _logger;

    public IngestDocumentHandler(
        IAppDbContext dbContext,
        IObjectStorage objectStorage,
        ITextExtractor textExtractor,
        ILanguageDetector languageDetector,
        TextChunker textChunker,
        IEmbeddingProvider embeddingProvider,
        IDocumentChunkStore chunkStore,
        IDocumentStatusNotifier statusNotifier,
        TimeProvider timeProvider,
        ILogger<IngestDocumentHandler> logger)
    {
        _dbContext = dbContext;
        _objectStorage = objectStorage;
        _textExtractor = textExtractor;
        _languageDetector = languageDetector;
        _textChunker = textChunker;
        _embeddingProvider = embeddingProvider;
        _chunkStore = chunkStore;
        _statusNotifier = statusNotifier;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task Handle(IngestDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _dbContext.Documents.FirstOrDefaultAsync(candidate => candidate.Id == request.DocumentId, cancellationToken);
        if (document is null || document.Status is DocumentStatus.Ready or DocumentStatus.Failed)
        {
            return;
        }

        var startedAt = _timeProvider.GetTimestamp();
        Activity.Current?.SetTag(DocumentIdTag, document.Id);
        document.StartIngestion(_timeProvider.GetUtcNow());
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _statusNotifier.NotifyAsync(document, cancellationToken);

        var failure = await IngestAsync(document, cancellationToken);
        if (failure is { } reason)
        {
            document.FailIngestion(reason, _timeProvider.GetUtcNow());
            LogDocumentFailed(document.Id, reason);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _statusNotifier.NotifyAsync(document, cancellationToken);
        Duration.Record(
            _timeProvider.GetElapsedTime(startedAt).TotalSeconds,
            new KeyValuePair<string, object?>(OutcomeTag, failure?.ToString() ?? ReadyOutcome));
    }

    private async Task<DocumentFailureReason?> IngestAsync(Document document, CancellationToken cancellationToken)
    {
        IReadOnlyList<TextBlock>? blocks;
        using (ApplicationActivitySource.Instance.StartActivity("extract text"))
        {
            await using var content = await _objectStorage.OpenReadAsync(document.StorageKey, cancellationToken);
            if (content is null)
            {
                return DocumentFailureReason.FileMissing;
            }

            blocks = await _textExtractor.ExtractAsync(document.Format, content, cancellationToken);
        }

        if (blocks is null)
        {
            return DocumentFailureReason.Unreadable;
        }

        if (blocks.Count == 0)
        {
            return DocumentFailureReason.NoText;
        }

        var language = _languageDetector.Detect(string.Join(Environment.NewLine, blocks.Select(block => block.Text)));
        var chunks = SplitIntoChunks(blocks);
        await EmbedAndStoreAsync(document, language, chunks, cancellationToken);
        document.CompleteIngestion(language, _timeProvider.GetUtcNow());
        LogDocumentIngested(document.Id, chunks.Count);
        return null;
    }

    private IReadOnlyList<TextChunk> SplitIntoChunks(IReadOnlyList<TextBlock> blocks)
    {
        using var activity = ApplicationActivitySource.Instance.StartActivity("chunk text");
        var chunks = _textChunker.Split(blocks);
        activity?.SetTag(ChunkCountTag, chunks.Count);
        return chunks;
    }

    private async Task EmbedAndStoreAsync(
        Document document, DocumentLanguage language, IReadOnlyList<TextChunk> chunks, CancellationToken cancellationToken)
    {
        IReadOnlyList<float[]> embeddings;
        using (ApplicationActivitySource.Instance.StartActivity("embed chunks"))
        {
            embeddings = await _embeddingProvider.EmbedAsync(chunks.Select(chunk => chunk.Content).ToList(), cancellationToken);
        }

        using (ApplicationActivitySource.Instance.StartActivity("store chunks"))
        {
            await _chunkStore.ReplaceAsync(document, language, chunks, embeddings, _embeddingProvider.Model, cancellationToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Document {DocumentId} ingested in {ChunkCount} chunks")]
    private partial void LogDocumentIngested(Guid documentId, int chunkCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Document {DocumentId} could not be ingested: {FailureReason}")]
    private partial void LogDocumentFailed(Guid documentId, DocumentFailureReason failureReason);
}
