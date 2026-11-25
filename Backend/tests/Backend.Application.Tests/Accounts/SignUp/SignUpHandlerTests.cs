using AwesomeAssertions;
using Backend.Application.Accounts;
using Backend.Application.Accounts.SignUp;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Application.Tests.Accounts.SignUp;

public sealed class SignUpHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string Password = "Correct-horse-42";

    private const string WorkspaceName = "Rossi Consulting";

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Creates_the_account_with_its_own_tenant_owned_by_the_user_when_the_email_is_new()
    {
        var email = UniqueEmail();

        var result = await _host.SendAsync(new SignUpCommand(email, Password, $"  {WorkspaceName}  ", Language.It));

        result.IsSuccess.Should().BeTrue();
        var account = await FindAccountAsync(email);
        account.Should().BeEquivalentTo(new { Email = email, Language = Language.It, EmailConfirmed = false });
        var memberships = await _records.MembershipsOfAsync(account.Id);
        memberships.Select(membership => (membership.TenantName, membership.Role))
            .Should().Equal((WorkspaceName, TenantRole.Owner));
        (await _records.AuditEventsOfAsync(memberships[0].TenantId)).Should().Equal(
            (AuditAction.TenantCreated, AuditActorType.User, account.Id),
            (AuditAction.MembershipCreated, AuditActorType.User, account.Id));
    }

    [Fact]
    public async Task Queues_the_confirmation_link_in_the_user_language_when_the_email_is_new()
    {
        var email = UniqueEmail();

        await _host.SendAsync(new SignUpCommand(email, Password, WorkspaceName, Language.It));

        var account = await FindAccountAsync(email);
        var emails = await _records.QueuedEmailsToAsync(email);
        emails.Should().ContainSingle().Which.Subject.Should().Be("Conferma il tuo account kb-agent");
        emails[0].Link.AbsoluteUri.Should().StartWith($"{ApplicationHost.AdminBaseUrl}confirm-email#userId={account.Id}&token=");
    }

    [Fact]
    public async Task Queues_a_password_reset_link_without_creating_anything_when_the_email_has_an_account()
    {
        var email = UniqueEmail();
        await _host.SendAsync(new SignUpCommand(email, Password, WorkspaceName, Language.De));

        var result = await _host.SendAsync(new SignUpCommand(email, "Another-password-7", "Another workspace", Language.En));

        result.IsSuccess.Should().BeTrue();
        var account = await FindAccountAsync(email);
        (await _records.MembershipsOfAsync(account.Id)).Should().ContainSingle();
        var emails = await _records.QueuedEmailsToAsync(email);
        emails.Should().HaveCount(2);
        emails[1].Subject.Should().Be("Registrierungsversuch mit Ihrer E-Mail-Adresse");
        emails[1].Link.AbsoluteUri.Should().StartWith($"{ApplicationHost.AdminBaseUrl}reset-password#userId={account.Id}&token=");
    }

    [Theory]
    [InlineData("not-an-email", Password, WorkspaceName, nameof(SignUpCommand.Email), AccountErrors.EmailInvalidCode)]
    [InlineData("Mario <mario@kb-agent.test>", Password, WorkspaceName, nameof(SignUpCommand.Email), AccountErrors.EmailInvalidCode)]
    [InlineData(null, "Short-pw-1", WorkspaceName, nameof(SignUpCommand.Password), AccountErrors.PasswordInvalidCode)]
    [InlineData(null, "no-uppercase-123", WorkspaceName, nameof(SignUpCommand.Password), AccountErrors.PasswordInvalidCode)]
    [InlineData(null, "NO-LOWERCASE-123", WorkspaceName, nameof(SignUpCommand.Password), AccountErrors.PasswordInvalidCode)]
    [InlineData(null, "No-digits-at-all", WorkspaceName, nameof(SignUpCommand.Password), AccountErrors.PasswordInvalidCode)]
    [InlineData(null, Password, "   ", nameof(SignUpCommand.WorkspaceName), AccountErrors.WorkspaceNameInvalidCode)]
    public async Task Fails_with_the_invalid_field_without_creating_the_account_when_the_request_is_invalid(
        string? email, string password, string workspaceName, string field, string code)
    {
        var address = email ?? UniqueEmail();

        var result = await _host.SendAsync(new SignUpCommand(address, password, workspaceName, Language.En));

        result.Error.Fields.Should().Equal(new FieldError(field, code));
        (await FindAccountOrNullAsync(address)).Should().BeNull();
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_workspace_name_is_too_long()
    {
        var result = await _host.SendAsync(
            new SignUpCommand(UniqueEmail(), Password, new string('x', Tenant.NameMaxLength + 1), Language.En));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(SignUpCommand.WorkspaceName), AccountErrors.WorkspaceNameInvalidCode));
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_language_is_unknown()
    {
        var result = await _host.SendAsync(new SignUpCommand(UniqueEmail(), Password, WorkspaceName, (Language)99));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(SignUpCommand.Language), AccountErrors.LanguageInvalidCode));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static string UniqueEmail() => $"{Guid.CreateVersion7():N}@kb-agent.test";

    private async Task<UserAccount> FindAccountAsync(string email) =>
        await FindAccountOrNullAsync(email) ?? throw new InvalidOperationException($"No account for {email}.");

    private Task<UserAccount?> FindAccountOrNullAsync(string email) =>
        _host.RunAsync(services => services.GetRequiredService<IUserAccounts>().FindByEmailAsync(email));
}
