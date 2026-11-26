using NodeQuest.Shared.Models;

namespace NodeQuest.Features.Projects.Models;

public sealed class GameProject
{
    public ProjectId Id { get; set; } = ProjectId.New();
    public string Name { get; set; } = string.Empty;
    public DateOnly? TargetDeadline { get; set; }
}
