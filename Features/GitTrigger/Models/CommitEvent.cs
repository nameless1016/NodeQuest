using System.ComponentModel.DataAnnotations;

namespace NodeQuest.Features.GitTrigger.Models;

public sealed class CommitEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }

    [MaxLength(64)]
    public string Sha { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Author { get; set; } = string.Empty;

    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

    /// <summary>JSON array of AppliedAction.</summary>
    public string AppliedActionsJson { get; set; } = "[]";
}

public sealed class AppliedAction
{
    public string TaskKey { get; set; } = string.Empty;
    public string IntendedStatus { get; set; } = string.Empty;
    public bool Applied { get; set; }
    public string? Reason { get; set; }
}
