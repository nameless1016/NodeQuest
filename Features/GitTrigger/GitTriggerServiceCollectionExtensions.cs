using Microsoft.Extensions.DependencyInjection;
using NodeQuest.Features.GitTrigger.Services;

namespace NodeQuest.Features.GitTrigger;

public static class GitTriggerServiceCollectionExtensions
{
    public static IServiceCollection AddGitTriggerFeature(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<CommitTagParser>();
        services.AddScoped<GitTriggerService>();
        return services;
    }
}
