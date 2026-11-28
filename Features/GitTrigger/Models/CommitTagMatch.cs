namespace NodeQuest.Features.GitTrigger.Models;

public sealed class CommitTagMatch
{
    public string CommitHash { get; set; } = string.Empty;
    public string TaskKey { get; set; } = string.Empty;
    public string IntendedStatus { get; set; } = string.Empty;
    public string RawMessage { get; set; } = string.Empty;
}
