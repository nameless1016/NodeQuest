using Microsoft.EntityFrameworkCore;
using NodeQuest.Features.ScopeGuard.Models;
using NodeQuest.Shared.Infrastructure;

namespace NodeQuest.Features.ScopeGuard.Services;

public sealed class ScopeGuardDataService(
    IDbContextFactory<AppDbContext> dbFactory)
{
    public async Task<ScopeBaseline?> GetLatestBaselineAsync(Guid projectId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.ScopeBaselines
            .Where(b => b.ProjectId == projectId)
            .OrderByDescending(b => b.LockedAt)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ScopeSettings> GetOrCreateSettingsAsync(Guid projectId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var settings = await db.ScopeSettings.FirstOrDefaultAsync(s => s.ProjectId == projectId, ct);
        if (settings is not null) return settings;

        settings = new ScopeSettings { ProjectId = projectId };
        db.ScopeSettings.Add(settings);
        await db.SaveChangesAsync(ct);
        return settings;
    }

    public async Task SaveSettingsAsync(ScopeSettings settings, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.ScopeSettings.FirstOrDefaultAsync(s => s.ProjectId == settings.ProjectId, ct);
        if (existing is null) { db.ScopeSettings.Add(settings); }
        else
        {
            existing.WarningThresholdPercent = settings.WarningThresholdPercent;
            existing.CriticalThresholdPercent = settings.CriticalThresholdPercent;
            existing.BufferPercent = settings.BufferPercent;
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<ScopeBaseline> LockBaselineAsync(Guid projectId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var nodes = await db.TaskNodes.Where(n => n.ProjectId == projectId).ToListAsync(ct);
        foreach (var n in nodes) n.IsBaseline = true;

        var baseline = new ScopeBaseline
        {
            ProjectId = projectId,
            LockedAt = DateTime.UtcNow,
            TotalBaselineHours = nodes.Sum(n => n.EstimateHours),
            TaskCount = nodes.Count
        };
        db.ScopeBaselines.Add(baseline);
        await db.SaveChangesAsync(ct);
        return baseline;
    }
}
