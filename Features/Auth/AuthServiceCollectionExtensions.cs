using Microsoft.Extensions.DependencyInjection;
using NodeQuest.Features.Auth.Services;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.Auth;

public static class AuthServiceCollectionExtensions
{
    public static IServiceCollection AddAuthFeature(this IServiceCollection services)
    {
        services.AddHttpClient<SupabaseAuthService>();
        services.AddScoped<AuthSessionService>();
        services.AddScoped<ICurrentUserService>(sp => sp.GetRequiredService<AuthSessionService>());
        return services;
    }
}
