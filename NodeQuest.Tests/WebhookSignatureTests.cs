using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NodeQuest.Features.GitTrigger.Services;
using Xunit;

namespace NodeQuest.Tests;

public class WebhookSignatureTests
{
    private readonly GitTriggerService _svc;

    public WebhookSignatureTests()
    {
        // GitTriggerService needs dependencies — test only the pure VerifySignature method
        // We'll test it via a thin wrapper
        _svc = CreateService();
    }

    private static GitTriggerService CreateService()
    {
        // Use minimal mocks — only VerifySignature is a pure method
        var parser = new CommitTagParser();
        var statusUpdater = new FakeStatusUpdater();
        var dbFactory = new FakeDbFactory();
        return new GitTriggerService(dbFactory, parser, statusUpdater);
    }

    [Fact] public void ValidSignature_ReturnsTrue()
    {
        var secret = "mysecret";
        var payload = "hello world";
        // Compute expected
        var key = System.Text.Encoding.UTF8.GetBytes(secret);
        var hash = System.Security.Cryptography.HMACSHA256.HashData(key, System.Text.Encoding.UTF8.GetBytes(payload));
        var sig = "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
        _svc.VerifySignature(payload, sig, secret).Should().BeTrue();
    }

    [Fact] public void InvalidSignature_ReturnsFalse()
    {
        _svc.VerifySignature("payload", "sha256=badhash", "secret").Should().BeFalse();
    }

    [Fact] public void MissingPrefix_ReturnsFalse()
    {
        _svc.VerifySignature("payload", "badhash", "secret").Should().BeFalse();
    }

    [Fact] public void EmptySignature_ReturnsFalse()
    {
        _svc.VerifySignature("payload", "", "secret").Should().BeFalse();
    }
}

// Minimal fakes so the service can be instantiated
internal sealed class FakeStatusUpdater : NodeQuest.Shared.Models.ITaskStatusUpdater
{
    public Task<NodeQuest.Shared.Models.TaskUpdateResult> SetStatusAsync(Guid nodeId, NodeQuest.Shared.Models.NodeTaskStatus newStatus, string? actorNote = null, CancellationToken ct = default)
        => Task.FromResult(NodeQuest.Shared.Models.TaskUpdateResult.Ok(newStatus, newStatus));
}

internal sealed class FakeDbFactory : Microsoft.EntityFrameworkCore.IDbContextFactory<NodeQuest.Shared.Infrastructure.AppDbContext>
{
    public NodeQuest.Shared.Infrastructure.AppDbContext CreateDbContext()
    {
        var opts = new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<NodeQuest.Shared.Infrastructure.AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new NodeQuest.Shared.Infrastructure.AppDbContext(opts);
    }
}
