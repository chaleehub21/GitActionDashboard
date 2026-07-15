namespace Dashboard.Domain.Entities;

public class TrackedRepo
{
    public string Repo { get; set; } = default!;
    public bool Enabled { get; set; } = true;
    public string? AddedBy { get; set; }
    public DateTimeOffset AddedAt { get; set; }
}
