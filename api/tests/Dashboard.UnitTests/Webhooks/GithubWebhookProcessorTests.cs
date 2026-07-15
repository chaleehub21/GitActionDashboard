using System.Text;
using Dashboard.Application.Shared.Notifications;
using Dashboard.Application.Shared.Services.SlackService;
using Dashboard.Application.Shared.Webhooks;
using Dashboard.Domain.Entities;
using Dashboard.Infrastructure.Db;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Xunit;

namespace Dashboard.UnitTests.Webhooks;

public class GithubWebhookProcessorTests
{
    private const string ValidWorkflowRunPayload = """
        {
          "action": "completed",
          "workflow_run": {
            "id": 123456,
            "name": "CI",
            "run_number": 42,
            "run_attempt": 1,
            "head_branch": "main",
            "head_sha": "abc123",
            "actor": { "login": "octocat" },
            "event": "push",
            "status": "completed",
            "conclusion": "success",
            "run_started_at": "2026-07-14T10:00:00Z",
            "updated_at": "2026-07-14T10:05:00Z"
          },
          "repository": { "full_name": "Decomplica-Tech/actions-dashboard" }
        }
        """;

    private static (DashboardDbContext db, IWorkflowRunBroadcaster broadcaster, ISlackNotifier slack, GithubWebhookProcessor processor)
        CreateProcessor(WorkflowRun? existingRun = null)
    {
        var db = new DashboardDbContext(new DbContextOptionsBuilder<DashboardDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        if (existingRun is not null)
        {
            db.WorkflowRuns.Add(existingRun);
            db.SaveChanges();
        }

        var broadcaster = Substitute.For<IWorkflowRunBroadcaster>();
        var slack = Substitute.For<ISlackNotifier>();
        return (db, broadcaster, slack, new GithubWebhookProcessor(db, broadcaster, slack));
    }

    [Fact]
    public async Task ProcessWorkflowRunAsync_upserts_a_correctly_mapped_run()
    {
        var (db, _, _, processor) = CreateProcessor();

        var result = await processor.ProcessWorkflowRunAsync(Encoding.UTF8.GetBytes(ValidWorkflowRunPayload));

        result.Should().BeTrue();
        var persisted = await db.WorkflowRuns.SingleAsync(r => r.Id == 123456);
        persisted.Repo.Should().Be("Decomplica-Tech/actions-dashboard");
        persisted.WorkflowName.Should().Be("CI");
        persisted.RunNumber.Should().Be(42);
        persisted.RunAttempt.Should().Be(1);
        persisted.Branch.Should().Be("main");
        persisted.CommitSha.Should().Be("abc123");
        persisted.Actor.Should().Be("octocat");
        persisted.Event.Should().Be("push");
        persisted.Status.Should().Be("completed");
        persisted.Conclusion.Should().Be("success");
        persisted.CompletedAt.Should().NotBeNull();
        persisted.DurationSec.Should().Be(300);
    }

    [Fact]
    public async Task ProcessWorkflowRunAsync_does_not_set_completed_at_while_run_is_in_progress()
    {
        var (db, _, _, processor) = CreateProcessor();
        var payload = ValidWorkflowRunPayload
            .Replace("\"status\": \"completed\"", "\"status\": \"in_progress\"")
            .Replace("\"conclusion\": \"success\"", "\"conclusion\": null");

        await processor.ProcessWorkflowRunAsync(Encoding.UTF8.GetBytes(payload));

        var persisted = await db.WorkflowRuns.SingleAsync(r => r.Id == 123456);
        persisted.Status.Should().Be("in_progress");
        persisted.CompletedAt.Should().BeNull();
    }

    [Theory]
    [InlineData("""{"action":"opened"}""")]
    [InlineData("""not json at all""")]
    public async Task ProcessWorkflowRunAsync_returns_false_for_unrecognized_or_invalid_payloads(string payload)
    {
        var (db, _, _, processor) = CreateProcessor();

        var result = await processor.ProcessWorkflowRunAsync(Encoding.UTF8.GetBytes(payload));

        result.Should().BeFalse();
        (await db.WorkflowRuns.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ProcessWorkflowRunAsync_sends_the_deploy_finished_slack_message_when_a_run_completes()
    {
        var (_, _, slack, processor) = CreateProcessor(existingRun: new WorkflowRun
        {
            Id = 123456,
            Repo = "Decomplica-Tech/actions-dashboard",
            WorkflowName = "CI",
            RunNumber = 42,
            RunAttempt = 1,
            Status = "in_progress",
        });

        await processor.ProcessWorkflowRunAsync(Encoding.UTF8.GetBytes(ValidWorkflowRunPayload));

        await slack.Received(1).SendAsync(
            "ทำการ :rocket: Deploy Decomplica-Tech/actions-dashboard แล้วครับ", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProcessWorkflowRunAsync_sends_the_deploy_started_slack_message_on_first_in_progress_sighting()
    {
        var (_, _, slack, processor) = CreateProcessor();
        var payload = ValidWorkflowRunPayload
            .Replace("\"status\": \"completed\"", "\"status\": \"in_progress\"")
            .Replace("\"conclusion\": \"success\"", "\"conclusion\": null");

        await processor.ProcessWorkflowRunAsync(Encoding.UTF8.GetBytes(payload));

        await slack.Received(1).SendAsync(
            "กำลังทำการ :rocket: Deploy Decomplica-Tech/actions-dashboard ครับ", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProcessWorkflowRunAsync_does_not_resend_deploy_finished_for_a_redelivered_completed_event()
    {
        var (_, _, slack, processor) = CreateProcessor(existingRun: new WorkflowRun
        {
            Id = 123456,
            Repo = "Decomplica-Tech/actions-dashboard",
            WorkflowName = "CI",
            RunNumber = 42,
            RunAttempt = 1,
            Status = "completed",
            Conclusion = "success",
        });

        await processor.ProcessWorkflowRunAsync(Encoding.UTF8.GetBytes(ValidWorkflowRunPayload));

        await slack.DidNotReceive().SendAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
