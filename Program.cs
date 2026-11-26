using NodeQuest.Features.GitTrigger;
using NodeQuest.Features.NodeMap;
using NodeQuest.Features.Projects;
using NodeQuest.Features.ScopeGuard;
using NodeQuest.Shared.Components;
using NodeQuest.Shared.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSharedInfrastructure();
builder.Services.AddProjectsFeature();
builder.Services.AddNodeMapFeature();
builder.Services.AddScopeGuardFeature();
builder.Services.AddGitTriggerFeature();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
