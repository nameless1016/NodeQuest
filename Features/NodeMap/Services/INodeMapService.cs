using NodeQuest.Features.NodeMap.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.NodeMap.Services;

public interface INodeMapService
{
    Task<IReadOnlyList<TaskNode>> GetNodesAsync(ProjectId projectId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NodeConnection>> GetConnectionsAsync(ProjectId projectId, CancellationToken cancellationToken = default);
    Task<bool> IsNodeBlockedAsync(Guid nodeId, CancellationToken cancellationToken = default);
}
