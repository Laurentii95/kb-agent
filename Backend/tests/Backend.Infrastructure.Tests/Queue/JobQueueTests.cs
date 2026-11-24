using System.Diagnostics;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Queue;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Backend.Infrastructure.Tests.Queue;

public sealed class JobQueueTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 11, 24, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Saves_a_pending_job_with_the_changes_that_enqueue_it()
    {
        var job = new TestJob(Guid.CreateVersion7());
        using var activity = new Activity("queue-test").Start();

        await using (var context = fixture.CreateDbContext(new TestUser()))
        {
            new JobQueue(context, new FakeTimeProvider(Now)).Enqueue(job);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var queued = await FindAsync(job);
        queued.Should().BeEquivalentTo(
            new
            {
                Type = TestJob.JobType,
                Status = JobStatus.Pending,
                Attempts = 0,
                RunAfter = Now,
                LockedUntil = (DateTimeOffset?)null,
                TraceParent = activity.Id,
                CreatedAt = Now,
            });
    }

    [Fact]
    public async Task Discards_the_job_when_the_transaction_that_enqueued_it_rolls_back()
    {
        var job = new TestJob(Guid.CreateVersion7());
        var owner = await fixture.CreateTenantAsync();

        await using (var context = fixture.CreateDbContext(owner))
        {
            await using var transaction = await context.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
            context.Memberships.Add(Membership.Create(owner.ActiveTenantId, Guid.CreateVersion7(), TenantRole.Member, Now));
            new JobQueue(context, new FakeTimeProvider(Now)).Enqueue(job);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            await transaction.RollbackAsync(TestContext.Current.CancellationToken);
        }

        (await FindAsync(job)).Should().BeNull();
    }

    private async Task<QueuedJob?> FindAsync(TestJob job)
    {
        await using var context = fixture.CreateDbContext(new TestUser());
        var jobs = await context.Jobs.AsNoTracking()
            .Where(queued => queued.Type == TestJob.JobType)
            .ToListAsync(TestContext.Current.CancellationToken);
        return jobs.SingleOrDefault(queued => queued.Payload.Deserialize<TestJob>() == job);
    }
}
