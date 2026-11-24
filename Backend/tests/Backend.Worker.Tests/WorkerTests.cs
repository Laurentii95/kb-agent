using System.Net;
using AwesomeAssertions;
using Backend.Application.Common.Emails;
using Backend.Application.Common.Jobs;
using Backend.Application.Emails.SendEmail;
using Backend.Infrastructure.Queue;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Worker.Tests;

public sealed class WorkerTests(WorkerFactory factory, PostgresFixture postgres, MailpitFixture mailpit) : IClassFixture<WorkerFactory>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private static readonly TimeSpan PollingInterval = TimeSpan.FromMilliseconds(200);

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Exposes_healthy_probes(string path)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sends_a_queued_email_and_removes_its_job()
    {
        _ = factory.Services;
        var recipient = $"{Guid.CreateVersion7():N}@kb-agent.test";
        var content = new EmailContent("Willkommen", "Hallo", ["Bitte bestätigen Sie Ihre Adresse."], null);
        var jobId = await EnqueueAsync(new SendEmailCommand(recipient, "de", content));

        var message = await mailpit.WaitForMessageAsync(recipient, Timeout);

        message.Subject.Should().Be("Willkommen");
        message.Html.Should().Contain("Hallo").And.Contain("Sie erhalten diese E-Mail");
        (await WaitForJobAsync(jobId, job => job is null)).Should().BeNull();
    }

    [Fact]
    public async Task Marks_a_job_failed_when_its_last_attempt_fails()
    {
        _ = factory.Services;

        var jobId = await EnqueueAsync(new UnhandledJob());

        var job = await WaitForJobAsync(jobId, job => job?.Status == JobStatus.Failed);
        job.Should().BeEquivalentTo(new { Status = JobStatus.Failed, Attempts = WorkerFactory.MaxAttempts });
    }

    private async Task<Guid> EnqueueAsync<TJob>(TJob job)
        where TJob : IJob
    {
        await using var context = postgres.CreateDbContext(factory.ConnectionString, new TestUser());
        new JobQueue(context, TimeProvider.System).Enqueue(job);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return context.Jobs.Local.Single().Id;
    }

    private async Task<QueuedJob?> WaitForJobAsync(Guid jobId, Func<QueuedJob?, bool> condition)
    {
        var deadline = TimeProvider.System.GetUtcNow() + Timeout;
        while (TimeProvider.System.GetUtcNow() < deadline)
        {
            await using var context = postgres.CreateDbContext(factory.ConnectionString, new TestUser());
            var job = await context.Jobs.AsNoTracking().SingleOrDefaultAsync(queued => queued.Id == jobId, TestContext.Current.CancellationToken);
            if (condition(job))
            {
                return job;
            }

            await Task.Delay(PollingInterval, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"Job {jobId} did not reach the expected state within {Timeout}.");
    }

    private sealed record UnhandledJob : IJob
    {
        public static string JobType => "Unhandled";
    }
}
