using NodeQuest.Shared.Models;

namespace NodeQuest.Features.ScopeGuard.Models;

public sealed class ScopeRiskAssessment
{
    public ProjectId ProjectId { get; set; }
    public int AddedTaskCount { get; set; }
    public RiskLevel RiskLevel { get; set; } = RiskLevel.Low;
    public string Summary { get; set; } = string.Empty;
}

public enum RiskLevel
{
    Low,
    Moderate,
    High
}
