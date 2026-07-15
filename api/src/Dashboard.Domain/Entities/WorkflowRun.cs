namespace Dashboard.Domain.Entities;

public class WorkflowRun
{
    public long Id { get; set; }
    public string Repo { get; set; } = default!;
    public string WorkflowName { get; set; } = default!;
    public int RunNumber { get; set; }
    public int RunAttempt { get; set; } = 1;
    public string? Branch { get; set; }
    public string? CommitSha { get; set; }
    public string? Actor { get; set; }
    public string? Event { get; set; }
    public string Status { get; set; } = default!;
    public string? Conclusion { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int? DurationSec { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
