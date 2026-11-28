namespace NodeQuest.Features.NodeMap.Models;

public sealed class NodeConnection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }

    /// <summary>Upstream (prerequisite) task.</summary>
    public Guid FromNodeId { get; set; }

    /// <summary>Downstream (blocked) task.</summary>
    public Guid ToNodeId { get; set; }
}
