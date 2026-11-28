using System.ComponentModel.DataAnnotations;

namespace NodeQuest.Features.GitTrigger.Models;

public sealed class GitIntegration
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }

    /// <summary>GitHub owner/repo, e.g. "nameless1016/NodeQuest".</summary>
    [MaxLength(200)]
    public string Repository { get; set; } = string.Empty;

    /// <summary>Stored via config/user-secrets — not logged.</summary>
    [MaxLength(200)]
    public string WebhookSecretHash { get; set; } = string.Empty;
}
