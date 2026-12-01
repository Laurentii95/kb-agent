using Backend.Application.Collections.GetCollection;
using Backend.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.SignalR;

namespace Backend.Infrastructure.RealTime;

/// <summary>Real-time changes of the documents, delivered to the signed-in users watching their collection.</summary>
public sealed class DocumentsHub : Hub
{
    /// <summary>The path the hub is served at.</summary>
    public const string Path = "/api/internal/hubs/documents";

    private const string NoPrincipalMessage = "The connection has no principal.";

    private readonly ISender _sender;

    private readonly ClaimsCurrentUser _currentUser;

    public DocumentsHub(ISender sender, ClaimsCurrentUser currentUser)
    {
        _sender = sender;
        _currentUser = currentUser;
    }

    /// <summary>Starts delivering the changes of the documents of a collection the caller has a grant on.</summary>
    /// <param name="collectionId">The collection to watch.</param>
    /// <exception cref="HubException">The collection does not exist or the caller has no grant on it.</exception>
    [HubMethodName("WatchCollection")]
    public async Task WatchCollectionAsync(Guid collectionId)
    {
        _currentUser.UseConnectionPrincipal(Context.User ?? throw new HubException(NoPrincipalMessage));
        var result = await _sender.Send(new GetCollectionQuery(collectionId), Context.ConnectionAborted);
        if (!result.IsSuccess)
        {
            throw new HubException(result.Error.Code);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, DocumentGroups.OfCollection(collectionId), Context.ConnectionAborted);
    }

    /// <summary>Stops delivering the changes of the documents of a collection.</summary>
    /// <param name="collectionId">The collection no longer watched.</param>
    [HubMethodName("UnwatchCollection")]
    public Task UnwatchCollectionAsync(Guid collectionId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, DocumentGroups.OfCollection(collectionId), Context.ConnectionAborted);
}
