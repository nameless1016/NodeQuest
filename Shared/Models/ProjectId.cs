namespace NodeQuest.Shared.Models;

/// <summary>Strongly-typed project identifier used across slices.</summary>
public readonly record struct ProjectId(Guid Value)
{
    public static ProjectId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}
