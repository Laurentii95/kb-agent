using Backend.Application.Common.Abstractions;
using Backend.Domain.Documents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Backend.Infrastructure.RealTime;

/// <summary>Sends the status changes of the documents to the connections watching their collection, through the backplane.</summary>
public sealed partial class SignalRDocumentStatusNotifier : IDocumentStatusNotifier
{
    /// <summary>The name of the message received by the clients.</summary>
    public const string MessageName = "DocumentStatusChanged";

    private readonly IHubContext<DocumentsHub> _hubContext;

    private readonly ILogger<SignalRDocumentStatusNotifier> _logger;

    public SignalRDocumentStatusNotifier(IHubContext<DocumentsHub> hubContext, ILogger<SignalRDocumentStatusNotifier> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyAsync(Document document, CancellationToken cancellationToken)
    {
        var message = new Message(document.Id, document.CollectionId, document.Status, document.FailureReason, document.Version);
        try
        {
            await _hubContext.Clients.Group(DocumentGroups.OfCollection(document.CollectionId))
                .SendAsync(MessageName, message, cancellationToken);
        }
        catch (RedisException exception)
        {
            LogNotificationLost(exception, document.Id, document.Status);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Status of document {DocumentId} not notified, {Status}: backplane unavailable")]
    private partial void LogNotificationLost(Exception exception, Guid documentId, DocumentStatus status);

    /// <summary>The status of a document, as the clients receive it.</summary>
    /// <param name="DocumentId">The identifier of the document.</param>
    /// <param name="CollectionId">The collection of the document.</param>
    /// <param name="Status">The stage of its ingestion.</param>
    /// <param name="FailureReason">Why the ingestion failed; null unless the document is failed.</param>
    /// <param name="Version">The row version after the change, sent back with an update.</param>
    public sealed record Message(
        Guid DocumentId, Guid CollectionId, DocumentStatus Status, DocumentFailureReason? FailureReason, uint Version);
}
