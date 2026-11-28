using Microsoft.EntityFrameworkCore;
using NodeQuest.Features.NodeMap.Models;
using NodeQuest.Shared.Infrastructure;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.NodeMap.Services;

public sealed class NodeMapService(
    IDbContextFactory<AppDbContext> dbFactory,
    DependencyService dependencyService) : INodeMapService, ITaskStatusUpdater
{
    public async Task<IReadOnlyList<TaskNode>> GetNodesAsync(Guid projectId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.TaskNodes.Where(n => n.ProjectId == projectId).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<NodeConnection>> GetConnectionsAsync(Guid projectId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.NodeConnections.Where(c => c.ProjectId == projectId).ToListAsync(ct);
    }

    public async Task<(TaskNode? node, string? error)> AddNodeAsync(TaskNode node, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        // Auto-generate key
        var prefix = (await db.Projects.FindAsync([node.ProjectId], ct))?.Key ?? "X";
        var maxNum = await db.TaskNodes
            .Where(n => n.ProjectId == node.ProjectId)
            .Select(n => n.Key)
            .ToListAsync(ct);
        var nextNum = maxNum
            .Select(k => { var parts = k.Split('-'); return parts.Length == 2 && int.TryParse(parts[1], out int n) ? n : 0; })
            .DefaultIfEmpty(0).Max() + 1;

        node.Id = Guid.NewGuid();
        node.Key = $"{prefix}-{nextNum}";
        node.CreatedAt = DateTime.UtcNow;
        node.Status = NodeTaskStatus.Todo;

        db.TaskNodes.Add(node);
        await db.SaveChangesAsync(ct);
        return (node, null);
    }

    public async Task<(TaskNode? node, string? error)> UpdateNodeAsync(TaskNode node, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.TaskNodes.FindAsync([node.Id], ct);
        if (existing is null) return (null, "Node not found.");

        existing.Title = node.Title;
        existing.Description = node.Description;
        existing.Category = node.Category;
        existing.EstimateHours = node.EstimateHours;
        existing.PositionX = node.PositionX;
        existing.PositionY = node.PositionY;
        await db.SaveChangesAsync(ct);
        return (existing, null);
    }

    public async Task<string?> DeleteNodeAsync(Guid nodeId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var node = await db.TaskNodes.FindAsync([nodeId], ct);
        if (node is null) return "Node not found.";

        db.TaskNodes.Remove(node);
        await db.NodeConnections.Where(c => c.FromNodeId == nodeId || c.ToNodeId == nodeId).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<(NodeConnection? conn, string? error)> AddConnectionAsync(Guid projectId, Guid fromId, Guid toId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        if (fromId == toId) return (null, "Cannot connect a task to itself.");

        var exists = await db.NodeConnections.AnyAsync(c => c.FromNodeId == fromId && c.ToNodeId == toId, ct);
        if (exists) return (null, "Connection already exists.");

        var allConnections = await db.NodeConnections.Where(c => c.ProjectId == projectId).ToListAsync(ct);
        if (dependencyService.WouldCreateCycle(allConnections, fromId, toId))
            return (null, "Adding this connection would create a cycle. Circular dependencies are not allowed.");

        var conn = new NodeConnection { Id = Guid.NewGuid(), ProjectId = projectId, FromNodeId = fromId, ToNodeId = toId };
        db.NodeConnections.Add(conn);

        // Update blocking status of downstream node
        var allNodes = await db.TaskNodes.Where(n => n.ProjectId == projectId).ToListAsync(ct);
        allConnections.Add(conn);
        var updates = dependencyService.RecalculateStatuses(allNodes, allConnections);
        foreach (var (id, status) in updates)
        {
            var n = allNodes.First(x => x.Id == id);
            n.Status = status;
        }

        await db.SaveChangesAsync(ct);
        return (conn, null);
    }

    public async Task DeleteConnectionAsync(Guid connectionId, Guid projectId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await db.NodeConnections.Where(c => c.Id == connectionId).ExecuteDeleteAsync(ct);

        // Re-evaluate blocking
        var allNodes = await db.TaskNodes.Where(n => n.ProjectId == projectId).ToListAsync(ct);
        var allConnections = await db.NodeConnections.Where(c => c.ProjectId == projectId).ToListAsync(ct);
        var updates = dependencyService.RecalculateStatuses(allNodes, allConnections);
        foreach (var (id, status) in updates)
            allNodes.First(x => x.Id == id).Status = status;
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdatePositionAsync(Guid nodeId, double x, double y, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await db.TaskNodes.Where(n => n.Id == nodeId)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.PositionX, x).SetProperty(n => n.PositionY, y), ct);
    }

    // ITaskStatusUpdater implementation (used by GitTrigger)
    public async Task<TaskUpdateResult> SetStatusAsync(Guid nodeId, NodeTaskStatus newStatus, string? actorNote = null, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var node = await db.TaskNodes.FindAsync([nodeId], ct);
        if (node is null) return TaskUpdateResult.Fail("Task not found.");

        var allConnections = await db.NodeConnections.Where(c => c.ProjectId == node.ProjectId).ToListAsync(ct);
        var allNodes = await db.TaskNodes.Where(n => n.ProjectId == node.ProjectId).ToListAsync(ct);

        var blocking = dependencyService.GetBlockingKeys(nodeId, allConnections, allNodes);
        if (blocking.Count > 0 && newStatus is NodeTaskStatus.InProgress or NodeTaskStatus.Done)
            return TaskUpdateResult.Fail($"Task is blocked by: {string.Join(", ", blocking)}");

        var prev = node.Status;
        node.Status = newStatus;
        if (newStatus == NodeTaskStatus.Done) node.CompletedAt = DateTime.UtcNow;
        else if (prev == NodeTaskStatus.Done) node.CompletedAt = null;

        // Re-evaluate all downstream
        var updates = dependencyService.RecalculateStatuses(allNodes, allConnections);
        foreach (var (id, status) in updates)
            allNodes.First(x => x.Id == id).Status = status;

        await db.SaveChangesAsync(ct);
        return TaskUpdateResult.Ok(prev, newStatus);
    }

    public async Task SeedSamplePipelineAsync(Guid projectId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var prefix = (await db.Projects.FindAsync([projectId], ct))?.Key ?? "X";
        var existing = await db.TaskNodes.Where(n => n.ProjectId == projectId).CountAsync(ct);

        var nodes = new[]
        {
            new TaskNode { ProjectId = projectId, Title = "3D Character Rig", Category = TaskCategory.Rigging, EstimateHours = 16, PositionX = 100, PositionY = 100 },
            new TaskNode { ProjectId = projectId, Title = "Animation Cycles", Category = TaskCategory.Animation, EstimateHours = 24, PositionX = 400, PositionY = 100 },
            new TaskNode { ProjectId = projectId, Title = "Engine Import", Category = TaskCategory.EngineImport, EstimateHours = 8, PositionX = 700, PositionY = 100 },
            new TaskNode { ProjectId = projectId, Title = "Concept Art", Category = TaskCategory.Design, EstimateHours = 12, PositionX = 100, PositionY = 280 },
            new TaskNode { ProjectId = projectId, Title = "Audio Effects", Category = TaskCategory.Audio, EstimateHours = 10, PositionX = 400, PositionY = 280 },
            new TaskNode { ProjectId = projectId, Title = "QA Pass", Category = TaskCategory.QA, EstimateHours = 8, PositionX = 700, PositionY = 280 },
        };

        int num = existing + 1;
        foreach (var n in nodes) { n.Id = Guid.NewGuid(); n.Key = $"{prefix}-{num++}"; n.CreatedAt = DateTime.UtcNow; }
        db.TaskNodes.AddRange(nodes);
        await db.SaveChangesAsync(ct);

        // Connect the main pipeline
        db.NodeConnections.AddRange(
            new NodeConnection { Id = Guid.NewGuid(), ProjectId = projectId, FromNodeId = nodes[0].Id, ToNodeId = nodes[1].Id },
            new NodeConnection { Id = Guid.NewGuid(), ProjectId = projectId, FromNodeId = nodes[1].Id, ToNodeId = nodes[2].Id },
            new NodeConnection { Id = Guid.NewGuid(), ProjectId = projectId, FromNodeId = nodes[2].Id, ToNodeId = nodes[5].Id },
            new NodeConnection { Id = Guid.NewGuid(), ProjectId = projectId, FromNodeId = nodes[4].Id, ToNodeId = nodes[5].Id }
        );
        await db.SaveChangesAsync(ct);

        // Update blocking states
        var allNodes = await db.TaskNodes.Where(n => n.ProjectId == projectId).ToListAsync(ct);
        var allConns = await db.NodeConnections.Where(c => c.ProjectId == projectId).ToListAsync(ct);
        var updates = dependencyService.RecalculateStatuses(allNodes, allConns);
        foreach (var (id, status) in updates) allNodes.First(x => x.Id == id).Status = status;
        await db.SaveChangesAsync(ct);
    }
}
