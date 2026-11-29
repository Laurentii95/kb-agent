using AwesomeAssertions;
using Backend.Application.Accounts.RequestPasswordReset;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Accounts.RequestPasswordReset;

public sealed class RequestPasswordResetHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const ClientApp UnknownApp = (ClientApp)99;

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Queues_the_reset_link_in_the_user_language_when_the_email_has_an_account()
    {
        var account = await Accounts.SignUpConfirmedAsync(Language.It);

        var result = await _host.SendAsync(new RequestPasswordResetCommand(account.Email, ClientApp.Admin));

        result.IsSuccess.Should().BeTrue();
        var reset = (await _records.QueuedEmailsToAsync(account.Email)).Last();
        reset.Subject.Should().Be("Reimposta la password di kb-agent");
        AccountScenarios.ReadLink(reset.Link).UserId.Should().Be(account.Id);
        reset.Link.AbsoluteUri.Should().StartWith($"{ApplicationHost.AdminBaseUrl}reset-password#");
    }

    [Fact]
    public async Task Queues_nothing_with_the_same_outcome_when_no_account_uses_the_email()
    {
        var email = AccountScenarios.UniqueEmail();

        var result = await _host.SendAsync(new RequestPasswordResetCommand(email, ClientApp.Admin));

        result.IsSuccess.Should().BeTrue();
        (await _records.QueuedEmailsToAsync(email)).Should().BeEmpty();
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_email_is_not_valid()
    {
        var result = await _host.SendAsync(new RequestPasswordResetCommand("not-an-email", ClientApp.Admin));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(RequestPasswordResetCommand.Email), AccountErrors.EmailInvalidCode));
    }

    [Fact]
    public async Task Queues_a_reset_link_to_the_web_app_when_the_request_comes_from_it()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        await _host.SendAsync(new RequestPasswordResetCommand(account.Email, ClientApp.Web));

        var reset = (await _records.QueuedEmailsToAsync(account.Email)).Last();
        reset.Link.AbsoluteUri.Should().StartWith($"{ApplicationHost.WebBaseUrl}reset-password#");
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_app_is_unknown()
    {
        var result = await _host.SendAsync(new RequestPasswordResetCommand(AccountScenarios.UniqueEmail(), UnknownApp));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(RequestPasswordResetCommand.App), AccountErrors.AppInvalidCode));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
