using Backend.Domain.Documents;

namespace Backend.Application.Common.Abstractions;

/// <summary>Tells the users watching a collection that the ingestion status of one of its documents changed.</summary>
public interface IDocumentStatusNotifier
{
    /// <summary>Notifies the current status of a document, once it is saved; a notification that cannot be delivered is lost.</summary>
    /// <param name="document">The document, with its saved status and failure reason.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public Task NotifyAsync(Document document, CancellationToken cancellationToken);
}
