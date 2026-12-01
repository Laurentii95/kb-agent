using System.Collections.Concurrent;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Documents;

namespace Backend.Testing;

/// <summary>Records the document status changes notified by the use cases under test, in order.</summary>
public sealed class RecordingDocumentStatusNotifier : IDocumentStatusNotifier
{
    private readonly ConcurrentQueue<(Guid DocumentId, DocumentStatus Status, DocumentFailureReason? FailureReason)> _notifications = new();

    /// <summary>The status changes notified so far, oldest first.</summary>
    public IReadOnlyList<(Guid DocumentId, DocumentStatus Status, DocumentFailureReason? FailureReason)> Notifications =>
        _notifications.ToList();

    public Task NotifyAsync(Document document, CancellationToken cancellationToken)
    {
        _notifications.Enqueue((document.Id, document.Status, document.FailureReason));
        return Task.CompletedTask;
    }

    /// <summary>Lists the status changes notified for one document, oldest first.</summary>
    /// <param name="documentId">The document.</param>
    /// <returns>The statuses and failure reasons notified.</returns>
    public IReadOnlyList<(DocumentStatus Status, DocumentFailureReason? FailureReason)> Of(Guid documentId) =>
        _notifications.Where(notification => notification.DocumentId == documentId)
            .Select(notification => (notification.Status, notification.FailureReason))
            .ToList();
}
