using NodeQuest.Features.ScopeGuard.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.ScopeGuard.Services;

public interface IScopeGuardService
{
    Task<ScopeRiskAssessment> EvaluateScopeAsync(ProjectId projectId, CancellationToken cancellationToken = default);
}
