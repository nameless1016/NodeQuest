using FluentAssertions;
using NodeQuest.Features.GitTrigger.Services;
using Xunit;

namespace NodeQuest.Tests;

public class CommitTagParserTests
{
    private readonly CommitTagParser _parser = new();

    [Fact] public void Parse_SingleDoneTag()
    {
        var results = _parser.Parse("abc123", "fix: stuff [done: NQ-1]");
        results.Should().HaveCount(1);
        results[0].TaskKey.Should().Be("NQ-1");
        results[0].IntendedStatus.Should().Be("Done");
    }

    [Fact] public void Parse_CaseInsensitive()
    {
        var results = _parser.Parse("abc", "[DONE: nq-5]");
        results.Should().HaveCount(1);
        results[0].TaskKey.Should().Be("NQ-5");
        results[0].IntendedStatus.Should().Be("Done");
    }

    [Fact] public void Parse_MultipleKeysInOneTag()
    {
        var results = _parser.Parse("abc", "[done: NQ-1, NQ-2, NQ-3]");
        results.Should().HaveCount(3);
        results.Select(r => r.TaskKey).Should().Contain(["NQ-1", "NQ-2", "NQ-3"]);
    }

    [Fact] public void Parse_MultipleTagsInMessage()
    {
        var results = _parser.Parse("abc", "[start: NQ-1] some work [done: NQ-2]");
        results.Should().HaveCount(2);
        results.Should().Contain(r => r.TaskKey == "NQ-1" && r.IntendedStatus == "InProgress");
        results.Should().Contain(r => r.TaskKey == "NQ-2" && r.IntendedStatus == "Done");
    }

    [Fact] public void Parse_ReopenTag()
    {
        var results = _parser.Parse("abc", "[reopen: NQ-7]");
        results.Should().HaveCount(1);
        results[0].IntendedStatus.Should().Be("Todo");
    }

    [Fact] public void Parse_NoTags_ReturnsEmpty()
    {
        var results = _parser.Parse("abc", "fix: normal commit message without tags");
        results.Should().BeEmpty();
    }

    [Fact] public void Parse_InvalidKey_Ignored()
    {
        // "TOOLONG-1" has 7-char prefix, regex requires 2-5
        var results = _parser.Parse("abc", "[done: TOOLONGKEY-1]");
        results.Should().BeEmpty();
    }

    [Fact] public void Parse_ShaAndMessageStoredOnResult()
    {
        var results = _parser.Parse("deadbeef", "msg [done: NQ-1]");
        results[0].CommitHash.Should().Be("deadbeef");
        results[0].RawMessage.Should().Contain("msg");
    }
}
