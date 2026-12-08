using System.Security.Claims;
using AwesomeAssertions;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Identity;
using Backend.Testing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Infrastructure.Tests.Identity;

public sealed class SessionCookieTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string Password = "Correct-horse-42";

    private const string AuthenticationCookie = "__Host-kb-agent";

    private const string TwoFactorCookie = "__Host-kb-agent-two-factor";

    private const string AuthenticationType = "Test";

    private readonly ApplicationHost _host = new(postgres);

    [Fact]
    public async Task Begins_the_two_factor_step_with_a_strict_host_cookie()
    {
        var (_, step) = await BeginTwoFactorAsync(Guid.CreateVersion7());

        var cookie = ApplicationHost.ResponseCookies(step).Should().ContainSingle(cookie => cookie.Name == TwoFactorCookie).Which;
        (cookie.Secure, cookie.HttpOnly, cookie.SameSite, cookie.Path.Value)
            .Should().Be((true, true, Microsoft.Net.Http.Headers.SameSiteMode.Strict, "/"));
    }

    [Fact]
    public async Task Finds_the_user_of_the_pending_two_factor_step()
    {
        var userId = Guid.CreateVersion7();
        var (_, step) = await BeginTwoFactorAsync(userId);

        var (found, _) = await _host.RunInRequestAsync(
            services => services.GetRequiredService<ISessionCookie>().FindTwoFactorUserAsync(), cookiesFrom: step);

        found.Should().Be(userId);
    }

    [Fact]
    public async Task Finds_no_user_when_no_two_factor_step_is_pending()
    {
        var (found, _) = await _host.RunInRequestAsync(
            services => services.GetRequiredService<ISessionCookie>().FindTwoFactorUserAsync());

        found.Should().BeNull();
    }

    [Fact]
    public async Task Ends_the_pending_two_factor_step_at_sign_in()
    {
        var userId = await CreateUserAsync();
        var (_, step) = await BeginTwoFactorAsync(userId);

        var (_, signIn) = await _host.RunInRequestAsync(
            async services =>
            {
                await services.GetRequiredService<ISessionCookie>()
                    .SignInAsync(userId, Guid.CreateVersion7(), TenantRole.Owner);
                return true;
            },
            cookiesFrom: step);

        var cookies = ApplicationHost.ResponseCookies(signIn);
        cookies.Should().Contain(cookie => cookie.Name == AuthenticationCookie);
        cookies.Should().ContainSingle(cookie => cookie.Name == TwoFactorCookie)
            .Which.Expires.Should().BeBefore(TimeProvider.System.GetUtcNow());
    }

    [Fact]
    public async Task Issues_the_session_again_with_the_same_tenant_and_the_language_of_the_user()
    {
        var userId = await CreateUserAsync();
        var tenantId = await JoinNewTenantAsync(userId, TenantRole.Admin);
        var signedIn = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(CurrentUserClaimTypes.UserId, userId.ToString()),
            new Claim(CurrentUserClaimTypes.TenantId, tenantId.ToString()),
            new Claim(CurrentUserClaimTypes.TenantRole, nameof(TenantRole.Admin)),
        ], AuthenticationType));

        var (_, refresh) = await _host.RunInRequestAsync(
            async services =>
            {
                await services.GetRequiredService<ISessionCookie>().RefreshAsync();
                return true;
            },
            user: signedIn);
        var session = await AuthenticateAsync(refresh);

        var claims = new[] { CurrentUserClaimTypes.UserId, CurrentUserClaimTypes.TenantId, CurrentUserClaimTypes.TenantRole, CurrentUserClaimTypes.Language }
            .Select(claimType => session?.FindFirstValue(claimType));
        claims
            .Should().Equal(userId.ToString(), tenantId.ToString(), nameof(TenantRole.Admin), "it");
    }

    [Fact]
    public async Task Issues_the_session_without_a_tenant_and_keeps_it_without_one_when_refreshed()
    {
        var userId = await CreateUserAsync();
        var (_, signIn) = await _host.RunInRequestAsync(async services =>
        {
            await services.GetRequiredService<ISessionCookie>().SignInWithoutTenantAsync(userId);
            return true;
        });
        var signedIn = await AuthenticateAsync(signIn);

        var (_, refresh) = await _host.RunInRequestAsync(
            async services =>
            {
                await services.GetRequiredService<ISessionCookie>().RefreshAsync();
                return true;
            },
            user: signedIn);
        var refreshed = await AuthenticateAsync(refresh);

        var claims = new[] { signedIn, refreshed }.SelectMany(session => new[]
        {
            session?.FindFirstValue(CurrentUserClaimTypes.UserId),
            session?.FindFirstValue(CurrentUserClaimTypes.TenantId),
            session?.FindFirstValue(CurrentUserClaimTypes.TenantRole),
        });
        claims.Should().Equal(userId.ToString(), null, null, userId.ToString(), null, null);
    }

    [Fact]
    public async Task Refuses_to_refresh_without_a_signed_in_user()
    {
        var refresh = () => _host.RunInRequestAsync(async services =>
        {
            await services.GetRequiredService<ISessionCookie>().RefreshAsync();
            return true;
        });

        await refresh.Should().ThrowAsync<InvalidOperationException>();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task<ClaimsPrincipal?> AuthenticateAsync(HttpContext cookiesFrom)
    {
        var (principal, _) = await _host.RunInRequestAsync(
            async services => (await (services.GetRequiredService<IHttpContextAccessor>().HttpContext
                    ?? throw new InvalidOperationException("The request has no HTTP context."))
                .AuthenticateAsync(IdentityConstants.ApplicationScheme)).Principal,
            cookiesFrom: cookiesFrom);
        return principal;
    }

    private Task<(bool Done, HttpContext HttpContext)> BeginTwoFactorAsync(Guid userId) =>
        _host.RunInRequestAsync(async services =>
        {
            await services.GetRequiredService<ISessionCookie>().BeginTwoFactorAsync(userId);
            return true;
        });

    private Task<Guid> CreateUserAsync() =>
        _host.RunAsync(async services =>
        {
            var user = User.Create($"{Guid.CreateVersion7():N}@kb-agent.test", Language.It);
            (await services.GetRequiredService<UserManager<User>>().CreateAsync(user, Password)).Succeeded
                .Should().BeTrue();
            return user.Id;
        });

    private async Task<Guid> JoinNewTenantAsync(Guid userId, TenantRole role)
    {
        var owner = await postgres.CreateTenantAsync();
        await using var context = postgres.CreateDbContext(owner);
        context.Memberships.Add(Membership.Create(owner.ActiveTenantId, userId, role, DateTimeOffset.UnixEpoch));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return owner.ActiveTenantId;
    }
}
