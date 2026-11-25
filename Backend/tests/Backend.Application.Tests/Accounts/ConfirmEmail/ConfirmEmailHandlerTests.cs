using AwesomeAssertions;
using Backend.Application.Accounts.ConfirmEmail;
using Backend.Application.Accounts.SignUp;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Application.Tests.Accounts.ConfirmEmail;

public sealed class ConfirmEmailHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const char FragmentSeparator = '&';

    private const char ValueSeparator = '=';

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Confirms_the_email_address_when_the_link_is_valid()
    {
        var email = await SignUpAsync();
        var (userId, token) = await ReadConfirmationLinkAsync(email);

        var result = await _host.SendAsync(new ConfirmEmailCommand(userId, token));

        result.IsSuccess.Should().BeTrue();
        (await IsConfirmedAsync(email)).Should().BeTrue();
    }

    [Fact]
    public async Task Fails_without_confirming_when_the_token_is_not_valid()
    {
        var email = await SignUpAsync();
        var (userId, _) = await ReadConfirmationLinkAsync(email);

        var result = await _host.SendAsync(new ConfirmEmailCommand(userId, "not-a-valid-token"));

        result.Error.Should().Be(AccountErrors.ConfirmationLinkInvalid);
        (await IsConfirmedAsync(email)).Should().BeFalse();
    }

    [Fact]
    public async Task Fails_when_the_account_does_not_exist()
    {
        var email = await SignUpAsync();
        var (_, token) = await ReadConfirmationLinkAsync(email);

        var result = await _host.SendAsync(new ConfirmEmailCommand(Guid.CreateVersion7(), token));

        result.Error.Should().Be(AccountErrors.ConfirmationLinkInvalid);
    }

    [Fact]
    public async Task Fails_with_the_invalid_fields_when_the_link_values_are_empty()
    {
        var result = await _host.SendAsync(new ConfirmEmailCommand(Guid.Empty, string.Empty));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(ConfirmEmailCommand.UserId), AccountErrors.ConfirmationLinkInvalid.Code),
            new FieldError(nameof(ConfirmEmailCommand.Token), AccountErrors.ConfirmationLinkInvalid.Code));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task<string> SignUpAsync()
    {
        var email = $"{Guid.CreateVersion7():N}@kb-agent.test";
        await _host.SendAsync(new SignUpCommand(email, "Correct-horse-42", "Workspace", Language.En));
        return email;
    }

    private async Task<(Guid UserId, string Token)> ReadConfirmationLinkAsync(string email)
    {
        var link = (await _records.QueuedEmailsToAsync(email)).Single().Link;
        var values = link.Fragment.TrimStart('#').Split(FragmentSeparator)
            .Select(pair => pair.Split(ValueSeparator, 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        return (Guid.Parse(values["userId"]), values["token"]);
    }

    private async Task<bool> IsConfirmedAsync(string email) =>
        await _host.RunAsync(services => services.GetRequiredService<IUserAccounts>().FindByEmailAsync(email))
            is { EmailConfirmed: true };
}
