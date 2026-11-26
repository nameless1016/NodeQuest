using Microsoft.Extensions.DependencyInjection;
using NodeQuest.Features.NodeMap.Services;

namespace NodeQuest.Features.NodeMap;

public static class NodeMapServiceCollectionExtensions
{
    public static IServiceCollection AddNodeMapFeature(this IServiceCollection services)
    {
        services.AddScoped<INodeMapService, NodeMapService>();
        return services;
    }
}
