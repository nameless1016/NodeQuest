using Microsoft.Extensions.DependencyInjection;
using NodeQuest.Features.ScopeGuard.Services;

namespace NodeQuest.Features.ScopeGuard;

public static class ScopeGuardServiceCollectionExtensions
{
    public static IServiceCollection AddScopeGuardFeature(this IServiceCollection services)
    {
        services.AddScoped<IScopeGuardService, ScopeGuardService>();
        return services;
    }
}
