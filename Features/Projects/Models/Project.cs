using System.ComponentModel.DataAnnotations;

namespace NodeQuest.Features.Projects.Models;

public sealed class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Supabase auth user ID of the project owner (null for legacy/local projects).</summary>
    public Guid? OwnerId { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Short uppercase key (2–5 chars), e.g. "NQ".</summary>
    [Required, MinLength(2), MaxLength(5)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public DateOnly? Deadline { get; set; }

    [Range(1, 100)]
    public int TeamSize { get; set; } = 1;

    [Range(1, 168)]
    public double HoursPerMemberPerWeek { get; set; } = 40;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
