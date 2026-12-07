# NodeQuest

> Node-based project management for small indie game teams — visualize asset dependencies, catch scope creep early, and auto-complete tasks from Git commits.

NodeQuest is a project management tool built specifically for small indie game teams working without a dedicated project manager. It models game development asset pipelines as connected task nodes, surfaces dependency blockers automatically, and warns teams when new tasks threaten their milestone deadlines.

## Features

1. **Projects & Dashboard** — Create and manage indie game projects with unique project keys (`2–5` uppercase letters), team capacity (`TeamSize`, `HoursPerMemberPerWeek`), target deadlines, and status/risk summary cards.
2. **Visual Node Map** — Interactive `Z.Blazor.Diagrams` canvas where tasks are connected (`3D Rig -> Animation -> Engine Import`). Upstream incomplete tasks automatically block downstream tasks, cycles and self-loops are rejected, and the critical path (longest chain by `EstimateHours`) can be highlighted.
3. **Scope Guard** — Lock a scope baseline and track tasks added afterward. Computes working-day capacity (Mon–Fri minus buffer), remaining hours, utilization, scope creep %, risk level (`Healthy` / `Warning` / `Critical`), projected finish date, and includes a "What-If" simulator plus inline warnings when adding tasks on the Node Map.
4. **Git Trigger** — Parses commit message tags (`[done: NQ-12]`, `[start: NQ-3, NQ-4]`, `[reopen: NQ-5]`) via an idempotent GitHub push webhook (`POST /api/webhooks/github/{projectKey}`) with `X-Hub-Signature-256` HMAC-SHA256 verification, plus an in-app commit message simulator.

## Screenshots

> _Placeholder: Add screenshots of the Project Dashboard, Visual Node Map, Scope Guard gauges, and Git Trigger simulator here._

## Tech Stack

- **Framework:** Blazor Web App on .NET 8 (C#), Interactive Server render mode
- **Node Editor:** [Z.Blazor.Diagrams](https://github.com/Blazor-Diagrams/Blazor.Diagrams) (`3.0.5`)
- **Persistence:** Entity Framework Core 8 + SQLite (code-first migrations)
- **Tests:** xUnit + FluentAssertions

## Architecture (Vertical Slices)

NodeQuest is organized by feature slice rather than technical layer. Each slice owns its `Pages/`, `Components/`, `Models/`, `Services/`, and DI extension method, and slices do not reference each other's internals. Cross-slice communication goes through shared contracts in `Shared/` (for example, `GitTrigger` calls `ITaskStatusUpdater` defined in `Shared/Models/` and implemented by `NodeMap`).

```text
NodeQuest/
├── Features/
│   ├── Projects/        # Project CRUD, validation, dashboard, demo seeder
│   ├── NodeMap/         # TaskNode/NodeConnection, DependencyService, Blazor.Diagrams canvas
│   ├── ScopeGuard/      # Baseline locking, ScopeGuardService calculations, What-If simulator
│   └── GitTrigger/      # CommitTagParser, GitHub webhook controller, commit simulator
├── Shared/
│   ├── Components/      # App shell, routing, MainLayout, NavMenu
│   ├── Models/          # Shared enums and cross-slice contracts (ITaskStatusUpdater)
│   └── Infrastructure/  # AppDbContext, EF Core migrations, SQLite setup
├── NodeQuest.Tests/     # xUnit unit tests (DependencyService, ScopeGuardService, CommitTagParser, webhook HMAC)
├── Program.cs
└── NodeQuest.csproj
```

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Run Locally (SQLite)

```bash
dotnet restore
dotnet tool restore
dotnet ef database update   # optional in Development; Program.cs auto-migrates SQLite on startup
dotnet run
```

### Connect to Supabase (PostgreSQL + Multi-User Auth)

1. Create a free project at [supabase.com](https://supabase.com).
2. In the **Supabase SQL Editor**, run the contents of [supabase/schema.sql](supabase/schema.sql) to create all tables, relationships, and Row Level Security (RLS) policies.
3. Copy your **Project URL**, **anon public key** (Project Settings → API), and **PostgreSQL connection string** (Project Settings → Database → URI).
4. Store them securely using `dotnet user-secrets` (locally) or environment variables (on your hosting platform) — **never commit keys to Git**:
   ```bash
   dotnet user-secrets set "Supabase:Url" "https://YOUR_PROJECT_REF.supabase.co"
   dotnet user-secrets set "Supabase:AnonKey" "YOUR_SUPABASE_ANON_KEY"
   dotnet user-secrets set "Supabase:DbConnectionString" "postgresql://postgres:YOUR_DB_PASSWORD@db.YOUR_PROJECT_REF.supabase.co:5432/postgres"
   ```
   On a cloud host (Railway, Render, Fly.io, Azure App Service), set the same keys as environment variables using `__` instead of `:` (`Supabase__Url`, `Supabase__AnonKey`, `Supabase__DbConnectionString`).
5. Run the app and sign up / sign in at `/login` or `/register` so each user sees and manages their own projects.

### Seed Demo Data

On the **Projects** page, click **Seed Demo Project** to create a sample project with a pre-connected asset pipeline (`3D Character Rig -> Animation Cycles -> Engine Import -> QA Pass`) and a locked baseline.

## Webhook Setup Guide

1. In NodeQuest, open your project's **Git Trigger** page (`/projects/{id}/gittrigger`), enter your `owner/repo` and webhook secret, and save.
2. You can also configure a fallback secret via user-secrets:
   ```bash
   dotnet user-secrets set "GitTrigger:WebhookSecret" "your-secret-here"
   ```
3. In GitHub: **Settings → Webhooks → Add webhook**:
   - **Payload URL:** `https://<your-host>/api/webhooks/github/<PROJECT_KEY>`
   - **Content type:** `application/json`
   - **Secret:** same secret configured above
   - **Events:** `Just the push event`
4. Include tags in commit messages (case-insensitive), e.g.:
   - `[done: NQ-1]` or `[done: NQ-1, NQ-2]`
   - `[start: NQ-3]`
   - `[reopen: NQ-4]`

## Running Tests

```bash
dotnet test
```

## Roadmap

- [x] **Projects** — Create, list, edit, dashboard, and demo seeder
- [x] **Visual Node Map** — `Z.Blazor.Diagrams` canvas, dependency blocking, cycle rejection, critical path
- [x] **Scope Guard** — Baseline locking, utilization & creep risk scoring, What-If simulator
- [x] **Git Trigger** — Commit tag parser, HMAC-verified GitHub webhook, commit simulator
- [x] **Tests** — xUnit unit tests for dependency graph, scope calculations, tag parsing, and webhook signatures

## Author

**Kurt Justin J. Malubay**, BSCS 3-F1
