using Microsoft.Extensions.DependencyInjection;
using NodeQuest.Features.Projects.Services;

namespace NodeQuest.Features.Projects;

public static class ProjectsServiceCollectionExtensions
{
    public static IServiceCollection AddProjectsFeature(this IServiceCollection services)
    {
        services.AddScoped<IProjectsService, ProjectsService>();
        return services;
    }
}
