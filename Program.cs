using Microsoft.EntityFrameworkCore;
using NodeQuest.Features.Auth;
using NodeQuest.Features.GitTrigger;
using NodeQuest.Features.NodeMap;
using NodeQuest.Features.Projects;
using NodeQuest.Features.ScopeGuard;
using NodeQuest.Shared.Components;
using NodeQuest.Shared.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSharedInfrastructure(builder.Configuration);
builder.Services.AddAuthFeature();
builder.Services.AddProjectsFeature();
builder.Services.AddNodeMapFeature();
builder.Services.AddScopeGuardFeature();
builder.Services.AddGitTriggerFeature(builder.Configuration);

builder.Services.AddControllers();

var app = builder.Build();

// Auto-migrate SQLite in Development (Supabase/PostgreSQL uses supabase/schema.sql)
var connStr = SharedServiceCollectionExtensions.ResolveConnectionString(builder.Configuration);
if (app.Environment.IsDevelopment() && !SharedServiceCollectionExtensions.IsPostgresConnectionString(connStr))
{
    using var scope = app.Services.CreateScope();
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
    await using var db = await factory.CreateDbContextAsync();
    await db.Database.MigrateAsync();
}
else if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapControllers();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }
