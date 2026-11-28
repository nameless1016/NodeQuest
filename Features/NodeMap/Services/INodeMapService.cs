using NodeQuest.Features.NodeMap.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.NodeMap.Services;

public interface INodeMapService
{
    Task<IReadOnlyList<TaskNode>> GetNodesAsync(Guid projectId, CancellationToken ct = default);
    Task<IReadOnlyList<NodeConnection>> GetConnectionsAsync(Guid projectId, CancellationToken ct = default);
    Task<(TaskNode? node, string? error)> AddNodeAsync(TaskNode node, CancellationToken ct = default);
    Task<(TaskNode? node, string? error)> UpdateNodeAsync(TaskNode node, CancellationToken ct = default);
    Task<string?> DeleteNodeAsync(Guid nodeId, CancellationToken ct = default);
    Task<(NodeConnection? conn, string? error)> AddConnectionAsync(Guid projectId, Guid fromId, Guid toId, CancellationToken ct = default);
    Task DeleteConnectionAsync(Guid connectionId, Guid projectId, CancellationToken ct = default);
    Task UpdatePositionAsync(Guid nodeId, double x, double y, CancellationToken ct = default);
    Task SeedSamplePipelineAsync(Guid projectId, CancellationToken ct = default);
    Task<TaskUpdateResult> SetStatusAsync(Guid nodeId, NodeTaskStatus newStatus, string? actorNote = null, CancellationToken ct = default);
}
