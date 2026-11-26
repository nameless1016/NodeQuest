using NodeQuest.Features.Projects.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.Projects.Services;

public sealed class ProjectsService : IProjectsService
{
    public Task<IReadOnlyList<GameProject>> GetProjectsAsync(CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<GameProject?> GetProjectByIdAsync(ProjectId id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<GameProject> CreateProjectAsync(string name, DateOnly? targetDeadline, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
