using Microsoft.Extensions.DependencyInjection;
using NodeQuest.Features.GitTrigger.Services;

namespace NodeQuest.Features.GitTrigger;

public static class GitTriggerServiceCollectionExtensions
{
    public static IServiceCollection AddGitTriggerFeature(this IServiceCollection services)
    {
        services.AddScoped<IGitTriggerService, GitTriggerService>();
        return services;
    }
}
