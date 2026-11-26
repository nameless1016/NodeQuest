using NodeQuest.Shared.Models;

namespace NodeQuest.Features.NodeMap.Models;

public sealed class TaskNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ProjectId ProjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public NodeTaskStatus Status { get; set; } = NodeTaskStatus.Pending;
}
