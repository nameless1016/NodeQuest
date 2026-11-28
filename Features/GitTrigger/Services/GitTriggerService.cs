using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NodeQuest.Features.GitTrigger.Models;
using NodeQuest.Shared.Infrastructure;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.GitTrigger.Services;

public sealed class GitTriggerService(
    IDbContextFactory<AppDbContext> dbFactory,
    CommitTagParser parser,
    ITaskStatusUpdater statusUpdater)
{
    public async Task<GitIntegration?> GetIntegrationAsync(Guid projectId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.GitIntegrations.FirstOrDefaultAsync(g => g.ProjectId == projectId, ct);
    }

    public async Task SaveIntegrationAsync(GitIntegration integration, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.GitIntegrations.FirstOrDefaultAsync(g => g.ProjectId == integration.ProjectId, ct);
        if (existing is null) { db.GitIntegrations.Add(integration); }
        else { existing.Repository = integration.Repository; existing.WebhookSecretHash = integration.WebhookSecretHash; }
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<CommitEvent>> GetEventsAsync(Guid projectId, int take = 50, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.CommitEvents
            .Where(e => e.ProjectId == projectId)
            .OrderByDescending(e => e.ReceivedAt)
            .Take(take)
            .ToListAsync(ct);
    }

    public bool VerifySignature(string payload, string signature, string secret)
    {
        if (string.IsNullOrEmpty(signature) || !signature.StartsWith("sha256=")) return false;
        var key = Encoding.UTF8.GetBytes(secret);
        var hash = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(payload));
        var computed = "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(computed),
            Encoding.ASCII.GetBytes(signature));
    }

    /// <summary>
    /// Process a push event payload (array of commits).
    /// Returns list of processed CommitEvents (idempotent — same SHA skipped).
    /// </summary>
    public async Task<IReadOnlyList<CommitEvent>> ProcessPushEventAsync(
        Guid projectId, string projectKey, JsonElement pushPayload, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var results = new List<CommitEvent>();

        if (!pushPayload.TryGetProperty("commits", out var commitsEl)) return results;

        foreach (var commitEl in commitsEl.EnumerateArray())
        {
            var sha = commitEl.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "";
            var message = commitEl.TryGetProperty("message", out var msgEl) ? msgEl.GetString() ?? "" : "";
            var author = commitEl.TryGetProperty("author", out var authEl) && authEl.TryGetProperty("name", out var nameEl)
                ? nameEl.GetString() ?? "" : "";

            if (string.IsNullOrEmpty(sha)) continue;

            // Idempotency check
            var alreadyApplied = await db.CommitEvents.AnyAsync(e => e.ProjectId == projectId && e.Sha == sha, ct);
            if (alreadyApplied) continue;

            var tags = parser.Parse(sha, message);
            var actions = new List<AppliedAction>();

            foreach (var tag in tags)
            {
                // Only process tags for this project
                if (!tag.TaskKey.StartsWith(projectKey + "-", StringComparison.OrdinalIgnoreCase)) continue;

                var node = await db.TaskNodes
                    .FirstOrDefaultAsync(n => n.ProjectId == projectId && n.Key == tag.TaskKey.ToUpperInvariant(), ct);

                if (node is null) { actions.Add(new AppliedAction { TaskKey = tag.TaskKey, IntendedStatus = tag.IntendedStatus, Applied = false, Reason = "Task key not found in project." }); continue; }

                var newStatus = Enum.Parse<NodeTaskStatus>(tag.IntendedStatus);
                var result = await statusUpdater.SetStatusAsync(node.Id, newStatus, $"git:{sha[..7]}", ct);
                actions.Add(new AppliedAction
                {
                    TaskKey = tag.TaskKey,
                    IntendedStatus = tag.IntendedStatus,
                    Applied = result.Success,
                    Reason = result.ErrorMessage
                });
            }

            var evt = new CommitEvent
            {
                ProjectId = projectId,
                Sha = sha,
                Message = message[..Math.Min(message.Length, 500)],
                Author = author,
                AppliedActionsJson = JsonSerializer.Serialize(actions)
            };
            db.CommitEvents.Add(evt);
            results.Add(evt);
        }

        await db.SaveChangesAsync(ct);
        return results;
    }

    /// <summary>Simulate parsing without applying — for the UI simulator.</summary>
    public IReadOnlyList<CommitTagMatch> Simulate(string sha, string message) =>
        parser.Parse(sha, message);
}
