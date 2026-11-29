using AwesomeAssertions;
using Backend.Application.Accounts.ResendEmailConfirmation;
using Backend.Application.Accounts.SignUp;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Application.Tests.Accounts.ResendEmailConfirmation;

public sealed class ResendEmailConfirmationHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string ConfirmationSubject = "Confirm your kb-agent account";

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Queues_a_new_confirmation_link_when_the_account_is_not_confirmed()
    {
        var email = await SignUpAsync();

        var result = await _host.SendAsync(new ResendEmailConfirmationCommand(email, ClientApp.Admin));

        result.IsSuccess.Should().BeTrue();
        (await _records.QueuedEmailsToAsync(email)).Select(queued => queued.Subject)
            .Should().Equal(ConfirmationSubject, ConfirmationSubject);
    }

    [Fact]
    public async Task Queues_nothing_when_the_account_is_already_confirmed()
    {
        var email = await SignUpAsync();
        await ConfirmAsync(email);

        var result = await _host.SendAsync(new ResendEmailConfirmationCommand(email, ClientApp.Admin));

        result.IsSuccess.Should().BeTrue();
        (await _records.QueuedEmailsToAsync(email)).Should().ContainSingle();
    }

    [Fact]
    public async Task Queues_nothing_with_the_same_outcome_when_no_account_uses_the_email()
    {
        var email = $"{Guid.CreateVersion7():N}@kb-agent.test";

        var result = await _host.SendAsync(new ResendEmailConfirmationCommand(email, ClientApp.Admin));

        result.IsSuccess.Should().BeTrue();
        (await _records.QueuedEmailsToAsync(email)).Should().BeEmpty();
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_email_is_not_valid()
    {
        var result = await _host.SendAsync(new ResendEmailConfirmationCommand("not-an-email", ClientApp.Admin));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(ResendEmailConfirmationCommand.Email), AccountErrors.EmailInvalidCode));
    }

    [Fact]
    public async Task Queues_a_confirmation_link_to_the_app_the_request_comes_from()
    {
        var email = await SignUpAsync();

        await _host.SendAsync(new ResendEmailConfirmationCommand(email, ClientApp.Web));

        var resent = (await _records.QueuedEmailsToAsync(email)).Last();
        resent.Link.AbsoluteUri.Should().StartWith($"{ApplicationHost.WebBaseUrl}confirm-email#");
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task<string> SignUpAsync()
    {
        var email = $"{Guid.CreateVersion7():N}@kb-agent.test";
        await _host.SendAsync(new SignUpCommand(email, "Correct-horse-42", "Workspace", Language.En));
        return email;
    }

    private Task<bool> ConfirmAsync(string email) => _host.RunAsync(async services =>
    {
        var accounts = services.GetRequiredService<IUserAccounts>();
        var account = await accounts.FindByEmailAsync(email) ?? throw new InvalidOperationException($"No account for {email}.");
        return await accounts.ConfirmEmailAsync(account.Id, await accounts.CreateEmailConfirmationTokenAsync(account.Id));
    });
}
