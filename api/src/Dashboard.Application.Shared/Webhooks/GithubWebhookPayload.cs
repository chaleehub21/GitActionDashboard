using System.Text.Json.Serialization;

namespace Dashboard.Application.Shared.Webhooks;

public class GithubWorkflowRunEvent
{
    public string Action { get; set; } = default!;

    [JsonPropertyName("workflow_run")]
    public GithubWorkflowRun WorkflowRun { get; set; } = default!;

    public GithubRepository Repository { get; set; } = default!;
}

public class GithubWorkflowRun
{
    public long Id { get; set; }
    public string Name { get; set; } = default!;

    [JsonPropertyName("run_number")]
    public int RunNumber { get; set; }

    [JsonPropertyName("run_attempt")]
    public int RunAttempt { get; set; } = 1;

    [JsonPropertyName("head_branch")]
    public string? HeadBranch { get; set; }

    [JsonPropertyName("head_sha")]
    public string? HeadSha { get; set; }

    public GithubActor? Actor { get; set; }

    public string? Event { get; set; }

    public string Status { get; set; } = default!;

    public string? Conclusion { get; set; }

    [JsonPropertyName("run_started_at")]
    public DateTimeOffset? RunStartedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; set; }
}

public class GithubActor
{
    public string Login { get; set; } = default!;
}

public class GithubRepository
{
    [JsonPropertyName("full_name")]
    public string FullName { get; set; } = default!;
}
