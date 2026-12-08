using AwesomeAssertions;
using Backend.Infrastructure.Identity;
using Backend.Testing;
using Xunit;

namespace Backend.Infrastructure.Tests.Identity;

public sealed class TenantCreationLockTests(PostgresFixture postgres)
{
    private static readonly TimeSpan WaitObserved = TimeSpan.FromMilliseconds(500);

    [Fact]
    public async Task Makes_a_second_creation_of_the_same_user_wait_until_the_first_transaction_ends()
    {
        var user = await postgres.CreateTenantAsync();
        await using var first = postgres.CreateDbContext(user);
        await using var second = postgres.CreateDbContext(user);
        await using var firstTransaction = await first.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await using var secondTransaction = await second.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await new TenantCreationLock(first).AcquireAsync(user.Id, TestContext.Current.CancellationToken);

        var waiting = new TenantCreationLock(second).AcquireAsync(user.Id, TestContext.Current.CancellationToken);
        await Task.Delay(WaitObserved, TestContext.Current.CancellationToken);
        var completedWhileHeld = waiting.IsCompleted;
        await firstTransaction.CommitAsync(TestContext.Current.CancellationToken);
        await waiting;

        completedWhileHeld.Should().BeFalse();
    }

    [Fact]
    public async Task Lets_creations_of_different_users_run_together()
    {
        var user = await postgres.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        await using var first = postgres.CreateDbContext(user);
        await using var second = postgres.CreateDbContext(other);
        await using var firstTransaction = await first.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await using var secondTransaction = await second.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await new TenantCreationLock(first).AcquireAsync(user.Id, TestContext.Current.CancellationToken);

        var acquire = () => new TenantCreationLock(second).AcquireAsync(other.Id, TestContext.Current.CancellationToken);

        await acquire.Should().CompleteWithinAsync(WaitObserved);
    }

    [Fact]
    public async Task Refuses_to_lock_outside_a_transaction()
    {
        var user = await postgres.CreateTenantAsync();
        await using var context = postgres.CreateDbContext(user);

        var acquire = () => new TenantCreationLock(context).AcquireAsync(user.Id, TestContext.Current.CancellationToken);

        await acquire.Should().ThrowAsync<InvalidOperationException>();
    }
}
