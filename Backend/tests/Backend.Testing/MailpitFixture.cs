using System.Net.Http.Json;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Xunit;

namespace Backend.Testing;

/// <summary>A Mailpit server that captures every email sent by the tests, shared by every test of a run.</summary>
public sealed class MailpitFixture : IAsyncLifetime
{
    private const string Image = "axllent/mailpit:v1.33.1";

    private const int SmtpContainerPort = 1025;

    private const int ApiContainerPort = 8025;

    private const string ReadinessPath = "/readyz";

    private static readonly TimeSpan PollingInterval = TimeSpan.FromMilliseconds(200);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IContainer _container = new ContainerBuilder(Image)
        .WithPortBinding(SmtpContainerPort, assignRandomHostPort: true)
        .WithPortBinding(ApiContainerPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer()
            .UntilHttpRequestIsSucceeded(request => request.ForPort(ApiContainerPort).ForPath(ReadinessPath)))
        .Build();

    private readonly HttpClient _api = new();

    /// <summary>The host name of the SMTP server.</summary>
    public string SmtpHost => _container.Hostname;

    /// <summary>The port of the SMTP server, which needs neither encryption nor authentication.</summary>
    public int SmtpPort => _container.GetMappedPublicPort(SmtpContainerPort);

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        _api.BaseAddress = new UriBuilder(Uri.UriSchemeHttp, _container.Hostname, _container.GetMappedPublicPort(ApiContainerPort)).Uri;
    }

    public async ValueTask DisposeAsync()
    {
        _api.Dispose();
        await _container.DisposeAsync();
    }

    /// <summary>Waits until an email delivered to the given address is captured.</summary>
    /// <param name="recipient">The address the email is delivered to.</param>
    /// <param name="timeout">How long to wait before failing.</param>
    /// <returns>The first captured email delivered to the address.</returns>
    public async Task<MailpitMessage> WaitForMessageAsync(string recipient, TimeSpan timeout)
    {
        var deadline = TimeProvider.System.GetUtcNow() + timeout;
        while (TimeProvider.System.GetUtcNow() < deadline)
        {
            var search = await GetAsync<SearchResponse>($"/api/v1/search?query={Uri.EscapeDataString($"to:\"{recipient}\"")}");
            if (search.Messages.FirstOrDefault() is { } summary)
            {
                return await ReadMessageAsync(summary.Id);
            }

            await Task.Delay(PollingInterval, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"No email to {recipient} was captured within {timeout}.");
    }

    private async Task<MailpitMessage> ReadMessageAsync(string id)
    {
        var message = await GetAsync<MessageResponse>($"/api/v1/message/{id}");
        var headers = await GetAsync<Dictionary<string, List<string>>>($"/api/v1/message/{id}/headers");
        return new MailpitMessage(
            message.Subject,
            message.To.Select(address => address.Address).ToList(),
            message.Html,
            message.Text,
            headers.ToDictionary(header => header.Key, IReadOnlyList<string> (header) => header.Value, StringComparer.OrdinalIgnoreCase));
    }

    private async Task<T> GetAsync<T>(string path) =>
        await _api.GetFromJsonAsync<T>(path, JsonOptions, TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException($"Mailpit returned an empty response for {path}.");

    private sealed record SearchResponse(List<MessageSummary> Messages);

    private sealed record MessageSummary(string Id);

    private sealed record MessageResponse(string Subject, List<MessageAddress> To, string Html, string Text);

    private sealed record MessageAddress(string Address);
}
