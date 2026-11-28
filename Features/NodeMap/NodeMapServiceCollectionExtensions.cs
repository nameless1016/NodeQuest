using Microsoft.Extensions.DependencyInjection;
using NodeQuest.Features.NodeMap.Services;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.NodeMap;

public static class NodeMapServiceCollectionExtensions
{
    public static IServiceCollection AddNodeMapFeature(this IServiceCollection services)
    {
        services.AddSingleton<DependencyService>();
        services.AddScoped<NodeMapService>();
        services.AddScoped<INodeMapService>(sp => sp.GetRequiredService<NodeMapService>());
        services.AddScoped<ITaskStatusUpdater>(sp => sp.GetRequiredService<NodeMapService>());
        return services;
    }
}
