using System.Security.Claims;
using AwesomeAssertions;
using Backend.Application.Accounts;
using Backend.Application.Tenants;
using Backend.Application.Tenants.CreateTenant;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Application.Tests.Tenants.CreateTenant;

public sealed class CreateTenantHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string AuthenticationCookie = "__Host-kb-agent=";

    private const string TenantName = "Bianchi Studio";

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Creates_the_tenant_owned_by_the_user_and_signs_in_there_when_the_user_belongs_to_no_tenant()
    {
        var account = await Accounts.CreateWithoutTenantAsync();

        var (result, httpContext) = await CreateAsync(AccountScenarios.SignedInWithoutTenant(account.Id), $"  {TenantName}  ");

        var tenant = result.Value;
        tenant.Should().Be(new ActiveTenantDto(tenant.Id, TenantName, TenantRole.Owner));
        (await _records.MembershipsOfAsync(account.Id)).Should().Equal((tenant.Id, TenantName, TenantRole.Owner));
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().Contain(AuthenticationCookie);
        (await _records.AuditEventsOfAsync(tenant.Id)).Should().BeEquivalentTo(
        [
            (AuditAction.TenantCreated, AuditActorType.User, (Guid?)account.Id),
            (AuditAction.MembershipCreated, AuditActorType.User, (Guid?)account.Id),
        ]);
    }

    [Fact]
    public async Task Creates_another_tenant_for_a_user_who_already_owns_one()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        var (result, _) = await CreateAsync(await Accounts.SignedInAsync(account), TenantName);

        (await _records.MembershipsOfAsync(account.Id)).Select(membership => membership.TenantId)
            .Should().HaveCount(2).And.Contain(result.Value.Id);
    }

    [Fact]
    public async Task Fails_without_a_new_tenant_when_the_user_already_owns_as_many_tenants_as_allowed()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var caller = await Accounts.SignedInAsync(account);
        for (var owned = 1; owned < TenantOptions.DefaultMaxOwnedTenantsPerUser; owned++)
        {
            await CreateAsync(caller, $"{TenantName} {owned}");
        }

        var (result, httpContext) = await CreateAsync(caller, TenantName);

        result.Error.Should().Be(TenantErrors.OwnedLimitReached);
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().NotContain(AuthenticationCookie);
        (await _records.MembershipsOfAsync(account.Id)).Should().HaveCount(TenantOptions.DefaultMaxOwnedTenantsPerUser);
    }

    [Fact]
    public async Task Counts_only_the_tenants_the_user_owns_against_the_limit()
    {
        var account = await Accounts.CreateWithoutTenantAsync();
        for (var joined = 0; joined < TenantOptions.DefaultMaxOwnedTenantsPerUser; joined++)
        {
            await postgres.AddMembershipAsync(await postgres.CreateTenantAsync(), account.Id, TenantRole.Admin);
        }

        var (result, _) = await CreateAsync(await Accounts.SignedInAsync(account), TenantName);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Fails_with_the_invalid_name_when_it_is_blank(string name)
    {
        var account = await Accounts.CreateWithoutTenantAsync();

        var (result, _) = await CreateAsync(AccountScenarios.SignedInWithoutTenant(account.Id), name);

        result.Error.Fields.Should().Equal(new FieldError(nameof(CreateTenantCommand.Name), TenantErrors.NameInvalidCode));
    }

    [Fact]
    public async Task Fails_with_the_invalid_name_when_it_is_too_long()
    {
        var account = await Accounts.CreateWithoutTenantAsync();

        var (result, _) = await CreateAsync(
            AccountScenarios.SignedInWithoutTenant(account.Id), new string('a', Tenant.NameMaxLength + 1));

        result.Error.Fields.Should().Equal(new FieldError(nameof(CreateTenantCommand.Name), TenantErrors.NameInvalidCode));
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new CreateTenantCommand(TenantName));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private Task<(Result<ActiveTenantDto> Result, HttpContext HttpContext)> CreateAsync(ClaimsPrincipal caller, string name) =>
        _host.SendInRequestAsync(new CreateTenantCommand(name), caller);
}
