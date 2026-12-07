using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace NodeQuest.Shared.Infrastructure;

public static class SharedServiceCollectionExtensions
{
    public static IServiceCollection AddSharedInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connStr = ResolveConnectionString(configuration);

        services.AddDbContextFactory<AppDbContext>(options =>
        {
            if (IsPostgresConnectionString(connStr))
                options.UseNpgsql(NormalizePostgresConnectionString(connStr!));
            else
                options.UseSqlite(string.IsNullOrWhiteSpace(connStr) ? "Data Source=nodequest.db" : connStr);
        });

        services.AddDatabaseDeveloperPageExceptionFilter();
        return services;
    }

    public static string? ResolveConnectionString(IConfiguration configuration)
        => configuration["Supabase:DbConnectionString"] is { Length: > 0 } sb
            ? sb
            : configuration.GetConnectionString("Default");

    public static bool IsPostgresConnectionString(string? connStr)
    {
        if (string.IsNullOrWhiteSpace(connStr)) return false;
        return connStr.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || connStr.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            || connStr.Contains("Host=", StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizePostgresConnectionString(string connStr)
    {
        if (!connStr.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !connStr.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return connStr;
        }

        var uri = new Uri(connStr);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
        var database = uri.AbsolutePath.TrimStart('/');
        var port = uri.Port > 0 ? uri.Port : 5432;

        return $"Host={uri.Host};Port={port};Database={database};Username={username};Password={password};SSL Mode=Require;Trust Server Certificate=true;";
    }
}
