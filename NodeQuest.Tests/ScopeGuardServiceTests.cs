using FluentAssertions;
using NodeQuest.Features.NodeMap.Models;
using NodeQuest.Features.Projects.Models;
using NodeQuest.Features.ScopeGuard.Models;
using NodeQuest.Features.ScopeGuard.Services;
using NodeQuest.Shared.Models;
using Xunit;

namespace NodeQuest.Tests;

public class ScopeGuardServiceTests
{
    private readonly ScopeGuardService _svc = new();
    private static readonly DateOnly Today = new(2024, 6, 3); // Monday

    private static Project Project(DateOnly? deadline = null, int teamSize = 2, double hoursPerWeek = 40) =>
        new() { Id = Guid.NewGuid(), Name = "Test", Key = "TS", TeamSize = teamSize, HoursPerMemberPerWeek = hoursPerWeek, Deadline = deadline };

    private static ScopeSettings Settings(double warn = 10, double crit = 25, double buffer = 0) =>
        new() { WarningThresholdPercent = warn, CriticalThresholdPercent = crit, BufferPercent = buffer };

    private static TaskNode Task(double hours, NodeTaskStatus status = NodeTaskStatus.Todo, bool baseline = true) =>
        new() { Id = Guid.NewGuid(), EstimateHours = hours, Status = status, IsBaseline = baseline, Key = "X-1", ProjectId = Guid.Empty };

    // --- Working day calculation ---
    [Fact] public void CountWorkingDays_MondayToFriday_Returns5()
    {
        var from = new DateOnly(2024, 6, 3); // Monday
        var to = new DateOnly(2024, 6, 8);   // Saturday
        _svc.CountWorkingDays(from, to).Should().Be(5);
    }

    [Fact] public void CountWorkingDays_SkipsWeekends()
    {
        var from = new DateOnly(2024, 6, 1); // Saturday
        var to = new DateOnly(2024, 6, 10);  // Monday
        _svc.CountWorkingDays(from, to).Should().Be(5); // Mon+Tue+Wed+Thu+Fri (3–7)
    }

    [Fact] public void CountWorkingDays_DeadlineInPast_Returns0()
    {
        _svc.CountWorkingDays(Today, Today.AddDays(-1)).Should().Be(0);
    }

    // --- Available hours ---
    [Fact] public void AvailableHours_NoDeadline_Returns0()
    {
        var p = Project(); // no deadline
        _svc.CalculateAvailableHours(p, Settings(), Today).Should().Be(0);
    }

    [Fact] public void AvailableHours_AppliesBuffer()
    {
        var p = Project(Today.AddDays(5), teamSize: 1, hoursPerWeek: 40); // 1 week = 5 workdays = 5*8=40h
        var avail = _svc.CalculateAvailableHours(p, Settings(buffer: 20), Today);
        avail.Should().BeApproximately(40 * 0.8, 2.0);
    }

    // --- Risk level ---
    [Fact] public void Risk_Healthy_WhenLowUtilAndNoCreep()
    {
        var p = Project(Today.AddDays(60));
        var nodes = new[] { Task(10) };
        var result = _svc.Assess(p, nodes, null, Settings(), Today);
        result.RiskLevel.Should().Be(RiskLevel.Healthy);
    }

    [Fact] public void Risk_Critical_WhenUtilizationOver100()
    {
        var p = Project(Today.AddDays(1)); // only 1 day of capacity
        var nodes = new[] { Task(1000) };
        var result = _svc.Assess(p, nodes, null, Settings(), Today);
        result.RiskLevel.Should().Be(RiskLevel.Critical);
    }

    [Fact] public void Risk_Warning_WhenCreepExceedsWarningThreshold()
    {
        var baseline = new ScopeBaseline { TotalBaselineHours = 100 };
        var p = Project(Today.AddDays(60));
        var nodes = new[] { Task(100, baseline: true), Task(12, baseline: false) }; // 12% creep
        var result = _svc.Assess(p, nodes, baseline, Settings(warn: 10, crit: 25), Today);
        result.RiskLevel.Should().Be(RiskLevel.Warning);
        result.CreepPercent.Should().BeApproximately(12, 0.5);
    }

    [Fact] public void Risk_Critical_WhenCreepExceedsCriticalThreshold()
    {
        var baseline = new ScopeBaseline { TotalBaselineHours = 100 };
        var p = Project(Today.AddDays(60));
        var nodes = new[] { Task(100, baseline: true), Task(30, baseline: false) }; // 30% creep
        var result = _svc.Assess(p, nodes, baseline, Settings(warn: 10, crit: 25), Today);
        result.RiskLevel.Should().Be(RiskLevel.Critical);
    }

    [Fact] public void WhatIf_AddsHypotheticalHours()
    {
        var p = Project(Today.AddDays(60));
        var nodes = new[] { Task(10) };
        var result = _svc.WhatIf(p, nodes, null, Settings(), Today, 500);
        result.RemainingHours.Should().BeApproximately(510, 0.1);
    }

    [Fact] public void NoCreep_WhenNoBaseline()
    {
        var p = Project(Today.AddDays(30));
        var result = _svc.Assess(p, [Task(50)], null, Settings(), Today);
        result.HasBaseline.Should().BeFalse();
        result.CreepPercent.Should().Be(0);
    }
}
