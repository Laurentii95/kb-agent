using System.Security.Claims;
using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Backend.Infrastructure.Tests.Identity;

public sealed class ClaimsCurrentUserTests
{
    private const string AuthenticationType = "Test";

    [Fact]
    public void Reads_the_user_the_tenant_and_the_role_from_the_claims()
    {
        var userId = Guid.CreateVersion7();
        var tenantId = Guid.CreateVersion7();

        var currentUser = CreateCurrentUser(AuthenticationType,
            new Claim(CurrentUserClaimTypes.UserId, userId.ToString()),
            new Claim(CurrentUserClaimTypes.TenantId, tenantId.ToString()),
            new Claim(CurrentUserClaimTypes.TenantRole, nameof(TenantRole.Admin)));

        currentUser.Should().BeEquivalentTo(new { UserId = userId, TenantId = tenantId, TenantRole = TenantRole.Admin });
    }

    [Fact]
    public void Returns_no_user_when_the_caller_is_not_authenticated()
    {
        var currentUser = CreateCurrentUser(authenticationType: null,
            new Claim(CurrentUserClaimTypes.UserId, Guid.CreateVersion7().ToString()),
            new Claim(CurrentUserClaimTypes.TenantId, Guid.CreateVersion7().ToString()),
            new Claim(CurrentUserClaimTypes.TenantRole, nameof(TenantRole.Owner)));

        currentUser.Should().BeEquivalentTo(new { UserId = (Guid?)null, TenantId = (Guid?)null, TenantRole = (TenantRole?)null });
    }

    [Theory]
    [InlineData("Superuser")]
    [InlineData("0")]
    public void Returns_no_role_when_the_role_claim_is_unknown(string role)
    {
        var currentUser = CreateCurrentUser(AuthenticationType, new Claim(CurrentUserClaimTypes.TenantRole, role));

        currentUser.TenantRole.Should().BeNull();
    }

    private static ClaimsCurrentUser CreateCurrentUser(string? authenticationType, params Claim[] claims) =>
        new(new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType)) },
        });
}
