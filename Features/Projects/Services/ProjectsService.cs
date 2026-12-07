using Microsoft.EntityFrameworkCore;
using NodeQuest.Features.Projects.Models;
using NodeQuest.Shared.Infrastructure;
using NodeQuest.Shared.Models;
using System.Text.RegularExpressions;

namespace NodeQuest.Features.Projects.Services;

public sealed class ProjectsService(
    IDbContextFactory<AppDbContext> dbFactory,
    ICurrentUserService currentUser) : IProjectsService
{
    public async Task<IReadOnlyList<Project>> GetProjectsAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var userId = currentUser.UserId;
        return await db.Projects
            .Where(p => userId.HasValue ? (p.OwnerId == userId.Value || p.OwnerId == null) : p.OwnerId == null)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Projects.FindAsync([id], ct);
    }

    public async Task<Project?> GetByKeyAsync(string key, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Projects.FirstOrDefaultAsync(p => p.Key == key.ToUpperInvariant(), ct);
    }

    public async Task<(Project? project, string? error)> CreateAsync(Project project, CancellationToken ct = default)
    {
        project.Key = project.Key.ToUpperInvariant();
        if (!Regex.IsMatch(project.Key, @"^[A-Z]{2,5}$"))
            return (null, "Key must be 2–5 uppercase letters (A-Z only).");
        if (project.Deadline.HasValue && project.Deadline.Value < DateOnly.FromDateTime(DateTime.Today))
            return (null, "Deadline must be in the future.");

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var exists = await db.Projects.AnyAsync(p => p.Key == project.Key, ct);
        if (exists) return (null, $"A project with key '{project.Key}' already exists.");

        project.Id = Guid.NewGuid();
        project.OwnerId = currentUser.UserId;
        project.CreatedAt = DateTime.UtcNow;
        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);
        return (project, null);
    }

    public async Task<(Project? project, string? error)> UpdateAsync(Project project, CancellationToken ct = default)
    {
        project.Key = project.Key.ToUpperInvariant();
        if (!Regex.IsMatch(project.Key, @"^[A-Z]{2,5}$"))
            return (null, "Key must be 2–5 uppercase letters.");

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.Projects.FindAsync([project.Id], ct);
        if (existing is null) return (null, "Project not found.");

        var keyConflict = await db.Projects.AnyAsync(p => p.Key == project.Key && p.Id != project.Id, ct);
        if (keyConflict) return (null, $"Key '{project.Key}' is already used by another project.");

        existing.Name = project.Name;
        existing.Key = project.Key;
        existing.Description = project.Description;
        existing.Deadline = project.Deadline;
        existing.TeamSize = project.TeamSize;
        existing.HoursPerMemberPerWeek = project.HoursPerMemberPerWeek;
        await db.SaveChangesAsync(ct);
        return (existing, null);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync(ct);
    }
}
