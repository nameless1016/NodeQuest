using Blazor.Diagrams.Core.Geometry;
using Blazor.Diagrams.Core.Models;
using NodeQuest.Features.NodeMap.Models;

namespace NodeQuest.Features.NodeMap.Components;

public sealed class TaskDiagramNodeModel : NodeModel
{
    public TaskNode Task { get; }
    public bool IsOnCriticalPath { get; set; }
    public IReadOnlyList<string> BlockingKeys { get; }

    public PortModel InputPort { get; }
    public PortModel OutputPort { get; }

    public TaskDiagramNodeModel(TaskNode task, bool isOnCriticalPath = false, IReadOnlyList<string>? blockingKeys = null)
        : base(new Point(task.PositionX, task.PositionY))
    {
        Task = task;
        IsOnCriticalPath = isOnCriticalPath;
        BlockingKeys = blockingKeys ?? [];
        InputPort = AddPort(PortAlignment.Left);
        OutputPort = AddPort(PortAlignment.Right);
    }
}
