namespace Dashboard.Application.Shared.Models;

/// <summary>Shared across the Runs and Repos features (run list/detail, and a repo's latest run).</summary>
public record WorkflowRunSummary(
    long Id,
    string Repo,
    string WorkflowName,
    int RunNumber,
    int RunAttempt,
    string? Branch,
    string? Actor,
    string Status,
    string? Conclusion,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    int? DurationSec);
