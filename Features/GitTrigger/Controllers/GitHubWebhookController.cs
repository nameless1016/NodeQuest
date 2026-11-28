using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using NodeQuest.Features.GitTrigger.Services;
using NodeQuest.Features.Projects.Services;

namespace NodeQuest.Features.GitTrigger.Controllers;

[ApiController]
[Route("api/webhooks/github")]
public sealed class GitHubWebhookController(
    GitTriggerService gitTriggerService,
    IProjectsService projectsService,
    IConfiguration configuration,
    ILogger<GitHubWebhookController> logger) : ControllerBase
{
    [HttpPost("{projectKey}")]
    public async Task<IActionResult> HandlePush(string projectKey, CancellationToken ct)
    {
        // Read raw body
        Request.EnableBuffering();
        using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync(ct);
        Request.Body.Position = 0;

        var project = await projectsService.GetByKeyAsync(projectKey, ct);
        if (project is null) return NotFound("Project not found.");

        // Retrieve secret from integration
        var integration = await gitTriggerService.GetIntegrationAsync(project.Id, ct);
        var secret = integration?.WebhookSecretHash ?? configuration["GitTrigger:WebhookSecret"] ?? "";

        if (!string.IsNullOrEmpty(secret))
        {
            var signature = Request.Headers["X-Hub-Signature-256"].FirstOrDefault() ?? "";
            if (!gitTriggerService.VerifySignature(body, signature, secret))
            {
                logger.LogWarning("Invalid webhook signature for project {Key}", projectKey);
                return Unauthorized("Invalid signature.");
            }
        }

        var payload = JsonDocument.Parse(body).RootElement;
        var events = await gitTriggerService.ProcessPushEventAsync(project.Id, project.Key, payload, ct);
        return Ok(new { processed = events.Count });
    }
}
