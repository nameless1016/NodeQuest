using NodeQuest.Features.NodeMap.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.NodeMap.Services;

public sealed class NodeMapService : INodeMapService
{
    public Task<IReadOnlyList<TaskNode>> GetNodesAsync(ProjectId projectId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<IReadOnlyList<NodeConnection>> GetConnectionsAsync(ProjectId projectId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<bool> IsNodeBlockedAsync(Guid nodeId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
