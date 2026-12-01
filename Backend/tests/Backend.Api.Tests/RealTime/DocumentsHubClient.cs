using Backend.Infrastructure.RealTime;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Xunit;

namespace Backend.Api.Tests.RealTime;

/// <summary>Connections to the documents hub that send the cookies of an API client, as the web apps do.</summary>
public static class DocumentsHubClient
{
    /// <summary>Builds a connection to the documents hub, through the API host and the cookies of a client.</summary>
    /// <param name="factory">The API host.</param>
    /// <param name="client">The client whose cookies authenticate the connection.</param>
    /// <returns>The connection, not started yet, disposed by the caller.</returns>
    public static HubConnection Create(ApiFactory factory, HttpClient client) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(factory.ClientOptions.BaseAddress, DocumentsHub.Path), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => new ClientHandler(client);
            })
            .Build();

    /// <summary>Builds and starts a connection to the documents hub.</summary>
    /// <param name="factory">The API host.</param>
    /// <param name="client">The client whose cookies authenticate the connection.</param>
    /// <returns>The started connection, disposed by the caller.</returns>
    public static async Task<HubConnection> ConnectAsync(ApiFactory factory, HttpClient client)
    {
        var connection = Create(factory, client);
        await connection.StartAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    private sealed class ClientHandler(HttpClient client) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using var forwarded = new HttpRequestMessage(request.Method, request.RequestUri) { Content = request.Content };
            foreach (var (name, values) in request.Headers)
            {
                forwarded.Headers.TryAddWithoutValidation(name, values);
            }

            return await client.SendAsync(forwarded, cancellationToken);
        }
    }
}
