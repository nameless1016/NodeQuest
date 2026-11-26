using NodeQuest.Features.Projects.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.Projects.Services;

public interface IProjectsService
{
    Task<IReadOnlyList<GameProject>> GetProjectsAsync(CancellationToken cancellationToken = default);
    Task<GameProject?> GetProjectByIdAsync(ProjectId id, CancellationToken cancellationToken = default);
    Task<GameProject> CreateProjectAsync(string name, DateOnly? targetDeadline, CancellationToken cancellationToken = default);
}
