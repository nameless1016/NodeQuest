using System.Text.RegularExpressions;
using NodeQuest.Features.GitTrigger.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.GitTrigger.Services;

/// <summary>
/// Pure parser — no I/O, fully unit-testable.
/// Parses tags like [done: NQ-12], [start: NQ-3, NQ-4], [reopen: NQ-5].
/// </summary>
public sealed class CommitTagParser
{
    private static readonly Regex TagRegex = new(
        @"\[(done|start|reopen)\s*:\s*([^\]]+)\]",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex KeyRegex = new(
        @"\b[A-Z]{2,5}-\d+\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public IReadOnlyList<CommitTagMatch> Parse(string sha, string message)
    {
        var results = new List<CommitTagMatch>();
        foreach (Match tagMatch in TagRegex.Matches(message))
        {
            var verb = tagMatch.Groups[1].Value.ToLowerInvariant();
            var status = verb switch
            {
                "done" => nameof(NodeTaskStatus.Done),
                "start" => nameof(NodeTaskStatus.InProgress),
                "reopen" => nameof(NodeTaskStatus.Todo),
                _ => null
            };
            if (status is null) continue;

            var keysRaw = tagMatch.Groups[2].Value;
            foreach (Match keyMatch in KeyRegex.Matches(keysRaw))
            {
                results.Add(new CommitTagMatch
                {
                    CommitHash = sha,
                    TaskKey = keyMatch.Value.ToUpperInvariant(),
                    IntendedStatus = status,
                    RawMessage = message
                });
            }
        }
        return results;
    }
}
