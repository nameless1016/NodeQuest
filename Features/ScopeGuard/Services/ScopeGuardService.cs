using NodeQuest.Features.ScopeGuard.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.ScopeGuard.Services;

public sealed class ScopeGuardService : IScopeGuardService
{
    public Task<ScopeRiskAssessment> EvaluateScopeAsync(ProjectId projectId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
