using NodeQuest.Features.Projects.Models;

namespace NodeQuest.Features.Projects.Services;

public interface IProjectsService
{
    Task<IReadOnlyList<Project>> GetProjectsAsync(CancellationToken ct = default);
    Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Project?> GetByKeyAsync(string key, CancellationToken ct = default);
    Task<(Project? project, string? error)> CreateAsync(Project project, CancellationToken ct = default);
    Task<(Project? project, string? error)> UpdateAsync(Project project, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
