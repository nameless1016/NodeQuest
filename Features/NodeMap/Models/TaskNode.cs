using System.ComponentModel.DataAnnotations;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.NodeMap.Models;

public sealed class TaskNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }

    /// <summary>Auto-generated per project, e.g. "NQ-1".</summary>
    [Required, MaxLength(20)]
    public string Key { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public TaskCategory Category { get; set; } = TaskCategory.Other;

    [Range(0, 10000)]
    public double EstimateHours { get; set; }

    public NodeTaskStatus Status { get; set; } = NodeTaskStatus.Todo;

    /// <summary>True when this node was part of the locked scope baseline.</summary>
    public bool IsBaseline { get; set; }

    public double PositionX { get; set; }
    public double PositionY { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}

public enum TaskCategory
{
    Design,
    Modeling,
    Rigging,
    Animation,
    Audio,
    Programming,
    EngineImport,
    QA,
    Other
}
