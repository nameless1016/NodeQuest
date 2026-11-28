using Microsoft.EntityFrameworkCore;
using NodeQuest.Features.GitTrigger.Models;
using NodeQuest.Features.NodeMap.Models;
using NodeQuest.Features.Projects.Models;
using NodeQuest.Features.ScopeGuard.Models;

namespace NodeQuest.Shared.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskNode> TaskNodes => Set<TaskNode>();
    public DbSet<NodeConnection> NodeConnections => Set<NodeConnection>();
    public DbSet<ScopeBaseline> ScopeBaselines => Set<ScopeBaseline>();
    public DbSet<ScopeSettings> ScopeSettings => Set<ScopeSettings>();
    public DbSet<GitIntegration> GitIntegrations => Set<GitIntegration>();
    public DbSet<CommitEvent> CommitEvents => Set<CommitEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<TaskNode>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ProjectId, x.Key }).IsUnique();
        });

        modelBuilder.Entity<NodeConnection>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.FromNodeId, x.ToNodeId }).IsUnique();
        });

        modelBuilder.Entity<ScopeBaseline>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<ScopeSettings>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.ProjectId).IsUnique();
        });

        modelBuilder.Entity<GitIntegration>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.ProjectId).IsUnique();
        });

        modelBuilder.Entity<CommitEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ProjectId, x.Sha }).IsUnique();
        });
    }
}
