using System.Text.Json;
using AwesomeAssertions;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Queue;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Backend.Infrastructure.Tests.Queue;

public sealed class JobConsumerTests(PostgresFixture fixture)
{
    private const int MaxAttempts = 3;

    private const int CompetingConsumers = 4;

    private const int CompetingJobs = 40;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);

    private static readonly QueueOptions QueueSettings = new()
    {
        MaxAttempts = MaxAttempts,
        RetryDelay = RetryDelay,
        LeaseDuration = LeaseDuration,
    };

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task Leases_a_due_job_and_hides_it_from_other_consumers()
    {
        var database = await fixture.CreateDatabaseAsync();
        var job = new TestJob(Guid.CreateVersion7());
        await EnqueueAsync(database, job);

        var leased = await LeaseAsync(database);
        var second = await LeaseAsync(database);

        leased.Should().NotBeNull();
        leased.Should().BeEquivalentTo(new { Type = TestJob.JobType, Attempts = 1 });
        leased?.Payload.Deserialize<TestJob>().Should().Be(job);
        second.Should().BeNull();
    }

    [Fact]
    public async Task Never_leases_the_same_job_twice_when_consumers_compete()
    {
        var database = await fixture.CreateDatabaseAsync();
        for (var i = 0; i < CompetingJobs; i++)
        {
            await EnqueueAsync(database, new TestJob(Guid.CreateVersion7()));
        }

        var leasedByConsumer = await Task.WhenAll(
            Enumerable.Range(0, CompetingConsumers).Select(_ => Task.Run(() => LeaseAllAsync(database))));

        var leased = leasedByConsumer.SelectMany(ids => ids).ToList();
        leased.Should().HaveCount(CompetingJobs).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Leases_a_job_again_when_its_lease_expires()
    {
        var database = await fixture.CreateDatabaseAsync();
        await EnqueueAsync(database, new TestJob(Guid.CreateVersion7()));
        var first = await LeaseAsync(database);

        _clock.Advance(LeaseDuration);
        var second = await LeaseAsync(database);

        second.Should().BeEquivalentTo(new { first?.Id, Attempts = 2 });
    }

    [Fact]
    public async Task Deletes_the_job_when_it_completes()
    {
        var database = await fixture.CreateDatabaseAsync();
        await EnqueueAsync(database, new TestJob(Guid.CreateVersion7()));
        var leased = await LeaseAsync(database) ?? throw new InvalidOperationException("No job was leased.");

        await using (var context = CreateContext(database))
        {
            await CreateConsumer(context).CompleteAsync(leased, TestContext.Current.CancellationToken);
        }

        (await ReadJobsAsync(database)).Should().BeEmpty();
    }

    [Fact]
    public async Task Retries_with_a_doubling_delay_when_the_job_fails()
    {
        var database = await fixture.CreateDatabaseAsync();
        await EnqueueAsync(database, new TestJob(Guid.CreateVersion7()));

        await FailNextAsync(database);
        _clock.Advance(RetryDelay - TimeSpan.FromSeconds(1));
        var beforeFirstRetry = await LeaseAsync(database);
        _clock.Advance(TimeSpan.FromSeconds(1));
        await FailNextAsync(database);
        _clock.Advance(RetryDelay * 2 - TimeSpan.FromSeconds(1));
        var beforeSecondRetry = await LeaseAsync(database);
        _clock.Advance(TimeSpan.FromSeconds(1));
        var secondRetry = await LeaseAsync(database);

        beforeFirstRetry.Should().BeNull();
        beforeSecondRetry.Should().BeNull();
        secondRetry.Should().BeEquivalentTo(new { Attempts = 3 });
    }

    [Fact]
    public async Task Marks_the_job_failed_when_it_has_no_attempts_left()
    {
        var database = await fixture.CreateDatabaseAsync();
        await EnqueueAsync(database, new TestJob(Guid.CreateVersion7()));

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            await FailNextAsync(database);
            _clock.Advance(RetryDelay * Math.Pow(2, attempt));
        }

        (await LeaseAsync(database)).Should().BeNull();
        (await ReadJobsAsync(database)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { Status = JobStatus.Failed, Attempts = MaxAttempts, LockedUntil = (DateTimeOffset?)null });
    }

    [Fact]
    public async Task Marks_the_job_failed_when_the_lease_of_its_last_attempt_expires()
    {
        var database = await fixture.CreateDatabaseAsync();
        await EnqueueAsync(database, new TestJob(Guid.CreateVersion7()));
        for (var attempt = 1; attempt < MaxAttempts; attempt++)
        {
            await FailNextAsync(database);
            _clock.Advance(RetryDelay * Math.Pow(2, attempt));
        }

        await LeaseAsync(database);
        _clock.Advance(LeaseDuration);

        (await LeaseAsync(database)).Should().BeNull();
        (await ReadJobsAsync(database)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { Status = JobStatus.Failed, Attempts = MaxAttempts });
    }

    [Fact]
    public async Task Counts_the_jobs_of_every_status()
    {
        var database = await fixture.CreateDatabaseAsync();
        await EnqueueAsync(database, new TestJob(Guid.CreateVersion7()));
        await EnqueueAsync(database, new TestJob(Guid.CreateVersion7()));

        await using var context = CreateContext(database);
        var counts = CreateConsumer(context).CountByStatus();

        counts.Should().BeEquivalentTo(new Dictionary<JobStatus, int> { [JobStatus.Pending] = 2, [JobStatus.Failed] = 0 });
    }

    private async Task EnqueueAsync(string database, TestJob job)
    {
        await using var context = CreateContext(database);
        new JobQueue(context, _clock).Enqueue(job);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<LeasedJob?> LeaseAsync(string database)
    {
        await using var context = CreateContext(database);
        return await CreateConsumer(context).LeaseAsync(TestContext.Current.CancellationToken);
    }

    private async Task FailNextAsync(string database)
    {
        await using var context = CreateContext(database);
        var consumer = CreateConsumer(context);
        var leased = await consumer.LeaseAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("No job was leased.");
        await consumer.FailAsync(leased, TestContext.Current.CancellationToken);
    }

    private async Task<List<Guid>> LeaseAllAsync(string database)
    {
        var leased = new List<Guid>();
        await using var context = CreateContext(database);
        var consumer = CreateConsumer(context);
        while (await consumer.LeaseAsync(TestContext.Current.CancellationToken) is { } job)
        {
            leased.Add(job.Id);
        }

        return leased;
    }

    private async Task<List<QueuedJob>> ReadJobsAsync(string database)
    {
        await using var context = CreateContext(database);
        return await context.Jobs.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
    }

    private JobConsumer CreateConsumer(AppDbContext context) => new(context, _clock, Options.Create(QueueSettings));

    private AppDbContext CreateContext(string database) => fixture.CreateDbContext(database, new TestUser());
}
