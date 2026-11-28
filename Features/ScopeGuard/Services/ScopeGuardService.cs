using NodeQuest.Features.NodeMap.Models;
using NodeQuest.Features.Projects.Models;
using NodeQuest.Features.ScopeGuard.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.ScopeGuard.Services;

/// <summary>
/// Pure calculation service — no database access.
/// All inputs are passed as parameters so it's fully unit-testable.
/// </summary>
public sealed class ScopeGuardService
{
    /// <summary>Count weekdays (Mon–Fri) from today (inclusive) to deadline (exclusive).</summary>
    public int CountWorkingDays(DateOnly from, DateOnly to)
    {
        if (to <= from) return 0;
        int days = 0;
        for (var d = from; d < to; d = d.AddDays(1))
            if (d.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
                days++;
        return days;
    }

    public double CalculateAvailableHours(Project project, ScopeSettings settings, DateOnly today)
    {
        if (!project.Deadline.HasValue || project.Deadline.Value <= today) return 0;

        var workDays = CountWorkingDays(today, project.Deadline.Value);
        var rawHours = workDays * (project.TeamSize * project.HoursPerMemberPerWeek / 5.0);
        return rawHours * (1.0 - settings.BufferPercent / 100.0);
    }

    public ScopeRiskAssessment Assess(
        Project project,
        IReadOnlyList<TaskNode> nodes,
        ScopeBaseline? baseline,
        ScopeSettings settings,
        DateOnly today)
    {
        var remainingHours = nodes
            .Where(n => n.Status != NodeTaskStatus.Done)
            .Sum(n => n.EstimateHours);

        var availableHours = CalculateAvailableHours(project, settings, today);

        double creepHours = 0;
        double totalBaselineHours = 0;
        double creepPercent = 0;

        if (baseline is not null)
        {
            totalBaselineHours = baseline.TotalBaselineHours;
            creepHours = nodes
                .Where(n => !n.IsBaseline)
                .Sum(n => n.EstimateHours);
            creepPercent = totalBaselineHours > 0 ? creepHours / totalBaselineHours * 100.0 : 0;
        }

        var utilization = availableHours > 0 ? remainingHours / availableHours : double.PositiveInfinity;

        RiskLevel riskLevel;
        if (utilization > 1.0 || creepPercent >= settings.CriticalThresholdPercent)
            riskLevel = RiskLevel.Critical;
        else if (utilization > 0.85 || creepPercent >= settings.WarningThresholdPercent)
            riskLevel = RiskLevel.Warning;
        else
            riskLevel = RiskLevel.Healthy;

        // Projected finish date
        DateTime? projectedFinish = null;
        if (project.TeamSize > 0 && project.HoursPerMemberPerWeek > 0)
        {
            var hoursPerDay = project.TeamSize * project.HoursPerMemberPerWeek / 5.0;
            var daysNeeded = hoursPerDay > 0 ? (int)Math.Ceiling(remainingHours / hoursPerDay) : int.MaxValue;
            var projected = today;
            var added = 0;
            while (added < daysNeeded)
            {
                projected = projected.AddDays(1);
                if (projected.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
                    added++;
            }
            projectedFinish = projected.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        return new ScopeRiskAssessment
        {
            ProjectId = project.Id,
            AvailableHours = availableHours,
            RemainingHours = remainingHours,
            CreepPercent = Math.Round(creepPercent, 1),
            Utilization = Math.Round(utilization, 3),
            RiskLevel = riskLevel,
            ProjectedFinishDate = projectedFinish,
            HasBaseline = baseline is not null,
            TotalBaselineHours = totalBaselineHours,
            CreepHours = creepHours
        };
    }

    /// <summary>"What if" simulation — adds hypothetical hours and returns the new risk level.</summary>
    public ScopeRiskAssessment WhatIf(
        Project project,
        IReadOnlyList<TaskNode> nodes,
        ScopeBaseline? baseline,
        ScopeSettings settings,
        DateOnly today,
        double additionalHours)
    {
        var fakeNode = new TaskNode
        {
            EstimateHours = additionalHours,
            Status = NodeTaskStatus.Todo,
            IsBaseline = false
        };
        var extended = nodes.Concat([fakeNode]).ToList();
        return Assess(project, extended, baseline, settings, today);
    }
}
