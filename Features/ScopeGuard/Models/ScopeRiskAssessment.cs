namespace NodeQuest.Features.ScopeGuard.Models;

public sealed class ScopeRiskAssessment
{
    public Guid ProjectId { get; init; }
    public double AvailableHours { get; init; }
    public double RemainingHours { get; init; }
    public double CreepPercent { get; init; }
    public double Utilization { get; init; }
    public RiskLevel RiskLevel { get; init; }
    public DateTime? ProjectedFinishDate { get; init; }
    public bool HasBaseline { get; init; }
    public double TotalBaselineHours { get; init; }
    public double CreepHours { get; init; }
}

public enum RiskLevel
{
    Healthy,
    Warning,
    Critical
}
