namespace NodeQuest.Features.ScopeGuard.Models;

public sealed class ScopeBaseline
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public DateTime LockedAt { get; set; } = DateTime.UtcNow;
    public double TotalBaselineHours { get; set; }
    public int TaskCount { get; set; }
}
