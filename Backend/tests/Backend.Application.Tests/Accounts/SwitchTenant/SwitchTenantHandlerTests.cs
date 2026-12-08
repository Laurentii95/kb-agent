using AwesomeAssertions;
using Backend.Application.Accounts.SwitchTenant;
using Backend.Application.Tests.Members;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Application.Tests.Accounts.SwitchTenant;

public sealed class SwitchTenantHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string AuthenticationCookie = "__Host-kb-agent=";

    private readonly ApplicationHost _host = new(postgres);

    private MemberScenarios Members => new(_host, postgres, new DatabaseRecords(postgres));

    [Fact]
    public async Task Issues_the_authentication_cookie_again_in_another_tenant_of_the_user()
    {
        var user = await Members.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        await postgres.AddMembershipAsync(other, user.UserId, TenantRole.Admin);

        var (result, httpContext) = await SwitchAsAsync(user, other.ActiveTenantId);

        result.IsSuccess.Should().BeTrue();
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().Contain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_without_a_new_cookie_when_the_user_is_not_a_member_of_the_tenant()
    {
        var user = await Members.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();

        var (result, httpContext) = await SwitchAsAsync(user, other.ActiveTenantId);

        result.Error.Should().Be(TenantErrors.NotFound);
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().NotContain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_with_the_same_error_when_the_tenant_does_not_exist()
    {
        var user = await Members.CreateTenantAsync();

        var (result, _) = await SwitchAsAsync(user, Guid.CreateVersion7());

        result.Error.Should().Be(TenantErrors.NotFound);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new SwitchTenantCommand(Guid.CreateVersion7()));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private Task<(Result Response, HttpContext HttpContext)> SwitchAsAsync(
        TenantUser user, Guid tenantId) =>
        _host.SendInRequestAsync(
            new SwitchTenantCommand(tenantId), AccountScenarios.SignedIn(user.UserId, user.TenantId, user.Role));
}
