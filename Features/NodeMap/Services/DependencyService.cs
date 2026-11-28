using NodeQuest.Features.NodeMap.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.NodeMap.Services;

/// <summary>
/// Pure domain service for dependency graph rules.
/// No DB access — works on in-memory collections so it's fully unit testable.
/// </summary>
public sealed class DependencyService
{
    /// <summary>
    /// Returns true if adding an edge FromNodeId -> ToNodeId would create a cycle.
    /// Uses iterative DFS from ToNodeId to see if FromNodeId is reachable.
    /// </summary>
    public bool WouldCreateCycle(IReadOnlyList<NodeConnection> connections, Guid fromId, Guid toId)
    {
        if (fromId == toId) return true; // self-loop

        // Build adjacency list (following edges in the existing graph)
        var adjacency = connections
            .GroupBy(c => c.FromNodeId)
            .ToDictionary(g => g.Key, g => g.Select(c => c.ToNodeId).ToList());

        // DFS from toId — if we reach fromId, adding fromId->toId creates a cycle
        var visited = new HashSet<Guid>();
        var stack = new Stack<Guid>();
        stack.Push(toId);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current == fromId) return true;
            if (!visited.Add(current)) continue;

            if (adjacency.TryGetValue(current, out var neighbours))
                foreach (var n in neighbours) stack.Push(n);
        }
        return false;
    }

    /// <summary>
    /// Determine whether a node is blocked (any upstream node is not Done).
    /// Returns the list of blocking task keys.
    /// </summary>
    public IReadOnlyList<string> GetBlockingKeys(
        Guid nodeId,
        IReadOnlyList<NodeConnection> connections,
        IReadOnlyList<TaskNode> allNodes)
    {
        var upstreamIds = connections
            .Where(c => c.ToNodeId == nodeId)
            .Select(c => c.FromNodeId)
            .ToHashSet();

        return allNodes
            .Where(n => upstreamIds.Contains(n.Id) && n.Status != NodeTaskStatus.Done)
            .Select(n => n.Key)
            .ToList();
    }

    /// <summary>
    /// Recalculates the status of every node in the graph after a status change,
    /// returning a dictionary of Guid -> new status for nodes that need updating.
    /// Does not mutate the input lists.
    /// </summary>
    public IReadOnlyDictionary<Guid, NodeTaskStatus> RecalculateStatuses(
        IReadOnlyList<TaskNode> nodes,
        IReadOnlyList<NodeConnection> connections)
    {
        var updates = new Dictionary<Guid, NodeTaskStatus>();

        foreach (var node in nodes)
        {
            if (node.Status == NodeTaskStatus.Done) continue; // Done nodes are not auto-changed

            var blocking = GetBlockingKeys(node.Id, connections, nodes);
            if (blocking.Count > 0 && node.Status != NodeTaskStatus.Blocked)
                updates[node.Id] = NodeTaskStatus.Blocked;
            else if (blocking.Count == 0 && node.Status == NodeTaskStatus.Blocked)
                updates[node.Id] = NodeTaskStatus.Todo;
        }

        return updates;
    }

    /// <summary>
    /// Returns the critical path as an ordered list of node IDs (longest by EstimateHours).
    /// Uses topological order + DP.
    /// </summary>
    public IReadOnlyList<Guid> GetCriticalPath(
        IReadOnlyList<TaskNode> nodes,
        IReadOnlyList<NodeConnection> connections)
    {
        if (nodes.Count == 0) return [];

        var nodeMap = nodes.ToDictionary(n => n.Id);
        var inEdges = connections.GroupBy(c => c.ToNodeId).ToDictionary(g => g.Key, g => g.Select(c => c.FromNodeId).ToList());
        var outEdges = connections.GroupBy(c => c.FromNodeId).ToDictionary(g => g.Key, g => g.Select(c => c.ToNodeId).ToList());

        // Topological sort (Kahn's algorithm)
        var inDegree = nodes.ToDictionary(n => n.Id, _ => 0);
        foreach (var c in connections) inDegree[c.ToNodeId]++;

        var queue = new Queue<Guid>(nodes.Where(n => inDegree[n.Id] == 0).Select(n => n.Id));
        var topoOrder = new List<Guid>();
        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            topoOrder.Add(id);
            if (outEdges.TryGetValue(id, out var outs))
                foreach (var o in outs)
                    if (--inDegree[o] == 0) queue.Enqueue(o);
        }

        // DP: longest path by hours
        var dist = nodes.ToDictionary(n => n.Id, n => n.EstimateHours);
        var prev = new Dictionary<Guid, Guid?>();
        foreach (var id in nodes) prev[id.Id] = null;

        foreach (var id in topoOrder)
        {
            if (!outEdges.TryGetValue(id, out var nexts)) continue;
            foreach (var next in nexts)
            {
                var newDist = dist[id] + nodeMap[next].EstimateHours;
                if (newDist > dist[next]) { dist[next] = newDist; prev[next] = id; }
            }
        }

        var endNode = dist.MaxBy(kv => kv.Value).Key;
        var path = new List<Guid>();
        for (Guid? cur = endNode; cur.HasValue; cur = prev[cur.Value])
            path.Add(cur.Value);
        path.Reverse();
        return path;
    }
}
