using System.Net.Http.Json;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests;

/// <summary>Clients of the internal API signed in to a new account, the owner of its own tenant.</summary>
public static class SignedInClient
{
    /// <summary>The password of the accounts created by the clients.</summary>
    public const string Password = "Correct-horse-42";

    private const string AccountPath = "/api/internal/account";

    /// <summary>Signs up with a new email address, confirms it and signs in, as a user of the web apps does.</summary>
    /// <param name="factory">The API host.</param>
    /// <param name="records">Reads the confirmation link from the queued email.</param>
    /// <param name="beforeLogin">Runs on the new account once it is confirmed and before it signs in, if given.</param>
    /// <returns>A client signed in to the new account, sending the antiforgery token on every request.</returns>
    public static async Task<HttpClient> CreateAsync(
        ApiFactory factory, DatabaseRecords records, Func<Guid, Task>? beforeLogin = null)
    {
        var client = await AntiforgeryClient.CreateAsync(factory);
        var email = $"{Guid.CreateVersion7():N}@kb-agent.test";
        using var signUp = await PostAsync(client, "sign-up", new { email, password = Password, workspaceName = "Workspace", language = "En" });
        var link = (await records.QueuedEmailsToAsync(email)).Single().Link;
        var values = link.Fragment.TrimStart('#').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        using var confirm = await PostAsync(client, "confirm-email", new { userId = values["userId"], token = values["token"] });
        if (beforeLogin is not null)
        {
            await beforeLogin(Guid.Parse(values["userId"]));
        }

        using var login = await PostAsync(client, "login", new { email, password = Password });
        using var session = await AntiforgeryClient.RenewTokenAsync(client);
        return client;
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body) =>
        client.PostAsJsonAsync($"{AccountPath}/{path}", body, TestContext.Current.CancellationToken);
}
