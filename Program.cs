using Microsoft.EntityFrameworkCore;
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
builder.Services.AddProjectsFeature();
builder.Services.AddNodeMapFeature();
builder.Services.AddScopeGuardFeature();
builder.Services.AddGitTriggerFeature(builder.Configuration);

builder.Services.AddControllers();

var app = builder.Build();

// Auto-migrate in Development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
    await using var db = await factory.CreateDbContextAsync();
    await db.Database.MigrateAsync();
}
else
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
