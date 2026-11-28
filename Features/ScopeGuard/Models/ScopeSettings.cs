using System.ComponentModel.DataAnnotations;

namespace NodeQuest.Features.ScopeGuard.Models;

public sealed class ScopeSettings
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }

    [Range(0, 100)]
    public double WarningThresholdPercent { get; set; } = 10;

    [Range(0, 100)]
    public double CriticalThresholdPercent { get; set; } = 25;

    [Range(0, 100)]
    public double BufferPercent { get; set; } = 15;
}
