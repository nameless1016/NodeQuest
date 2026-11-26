using NodeQuest.Features.GitTrigger.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.GitTrigger.Services;

public sealed class GitTriggerService : IGitTriggerService
{
    public Task<IReadOnlyList<CommitTagMatch>> ParseCommitMessagesAsync(ProjectId projectId, IEnumerable<string> commitMessages, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
