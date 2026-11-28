using FluentAssertions;
using NodeQuest.Features.NodeMap.Models;
using NodeQuest.Features.NodeMap.Services;
using NodeQuest.Shared.Models;
using Xunit;

namespace NodeQuest.Tests;

public class DependencyServiceTests
{
    private readonly DependencyService _svc = new();
    private static TaskNode Node(Guid id, NodeTaskStatus status = NodeTaskStatus.Todo, double hours = 1) =>
        new() { Id = id, Status = status, EstimateHours = hours, Key = id.ToString()[..6], ProjectId = Guid.NewGuid(), Title = "T" };

    private static NodeConnection Edge(Guid from, Guid to) =>
        new() { Id = Guid.NewGuid(), FromNodeId = from, ToNodeId = to, ProjectId = Guid.Empty };

    // --- Cycle detection ---
    [Fact] public void NoCycle_LinearChain_ReturnsFalse()
    {
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var conns = new[] { Edge(a, b), Edge(b, c) }.ToList();
        _svc.WouldCreateCycle(conns, a, b).Should().BeFalse();
        _svc.WouldCreateCycle(conns, b, c).Should().BeFalse();
    }

    [Fact] public void Cycle_AtoB_BtoA_ReturnsTrue()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var conns = new[] { Edge(a, b) }.ToList();
        _svc.WouldCreateCycle(conns, b, a).Should().BeTrue();
    }

    [Fact] public void SelfLoop_ReturnsTrue()
    {
        var a = Guid.NewGuid();
        _svc.WouldCreateCycle([], a, a).Should().BeTrue();
    }

    [Fact] public void TransitiveCycle_Detected()
    {
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var conns = new[] { Edge(a, b), Edge(b, c) }.ToList();
        // Adding c->a creates cycle
        _svc.WouldCreateCycle(conns, c, a).Should().BeTrue();
    }

    // --- Blocking ---
    [Fact] public void NodeIsBlocked_WhenUpstreamNotDone()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var nodes = new[] { Node(a, NodeTaskStatus.InProgress), Node(b) };
        var conns = new[] { Edge(a, b) };
        var blocking = _svc.GetBlockingKeys(b, conns, nodes);
        blocking.Should().HaveCount(1);
    }

    [Fact] public void NodeIsNotBlocked_WhenAllUpstreamDone()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var nodes = new[] { Node(a, NodeTaskStatus.Done), Node(b) };
        var conns = new[] { Edge(a, b) };
        var blocking = _svc.GetBlockingKeys(b, conns, nodes);
        blocking.Should().BeEmpty();
    }

    [Fact] public void RecalculateStatuses_BlocksDownstream()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var nodes = new[] { Node(a, NodeTaskStatus.InProgress), Node(b, NodeTaskStatus.Todo) };
        var conns = new[] { Edge(a, b) };
        var updates = _svc.RecalculateStatuses(nodes, conns);
        updates.Should().ContainKey(b).WhoseValue.Should().Be(NodeTaskStatus.Blocked);
    }

    [Fact] public void RecalculateStatuses_UnblocksWhenAllDone()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var nodes = new[] { Node(a, NodeTaskStatus.Done), Node(b, NodeTaskStatus.Blocked) };
        var conns = new[] { Edge(a, b) };
        var updates = _svc.RecalculateStatuses(nodes, conns);
        updates.Should().ContainKey(b).WhoseValue.Should().Be(NodeTaskStatus.Todo);
    }

    [Fact] public void RecalculateStatuses_MultipleUpstream_AllMustBeDone()
    {
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        // a and b both upstream of c; a=Done, b=InProgress => c stays/becomes Blocked
        var nodes = new[] { Node(a, NodeTaskStatus.Done), Node(b, NodeTaskStatus.InProgress), Node(c, NodeTaskStatus.Todo) };
        var conns = new[] { Edge(a, c), Edge(b, c) };
        var updates = _svc.RecalculateStatuses(nodes, conns);
        updates.Should().ContainKey(c).WhoseValue.Should().Be(NodeTaskStatus.Blocked);
    }

    // --- Critical path ---
    [Fact] public void CriticalPath_LinearChain_ReturnsAll()
    {
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var nodes = new[] { Node(a, hours: 10), Node(b, hours: 5), Node(c, hours: 3) };
        var conns = new[] { Edge(a, b), Edge(b, c) };
        var path = _svc.GetCriticalPath(nodes, conns);
        path.Should().Equal([a, b, c]);
    }

    [Fact] public void CriticalPath_SelectsLongestBranch()
    {
        var (a, b, c, d) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        // a->b (10+5) vs a->c->d (10+2+2)
        var nodes = new[] { Node(a, hours: 10), Node(b, hours: 5), Node(c, hours: 2), Node(d, hours: 2) };
        var conns = new[] { Edge(a, b), Edge(a, c), Edge(c, d) };
        var path = _svc.GetCriticalPath(nodes, conns);
        path.Should().Contain(a).And.Contain(b);
        path.Should().NotContain(d);
    }
}
