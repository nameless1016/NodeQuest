using NodeQuest.Features.GitTrigger.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.GitTrigger.Services;

public interface IGitTriggerService
{
    Task<IReadOnlyList<CommitTagMatch>> ParseCommitMessagesAsync(ProjectId projectId, IEnumerable<string> commitMessages, CancellationToken cancellationToken = default);
}
