namespace NodeQuest.Shared.Models;

/// <summary>
/// Cross-slice contract: GitTrigger uses this to update task status
/// while keeping dependency rules inside the NodeMap slice.
/// </summary>
public interface ITaskStatusUpdater
{
    Task<TaskUpdateResult> SetStatusAsync(Guid nodeId, NodeTaskStatus newStatus, string? actorNote = null, CancellationToken ct = default);
}

public sealed class TaskUpdateResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public NodeTaskStatus? PreviousStatus { get; init; }
    public NodeTaskStatus? NewStatus { get; init; }

    public static TaskUpdateResult Ok(NodeTaskStatus prev, NodeTaskStatus next) =>
        new() { Success = true, PreviousStatus = prev, NewStatus = next };

    public static TaskUpdateResult Fail(string reason) =>
        new() { Success = false, ErrorMessage = reason };
}
