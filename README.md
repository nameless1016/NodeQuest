# NodeQuest

> Node-based project management for small indie game teams — visualize asset dependencies, catch scope creep early, and auto-complete tasks from Git commits.

NodeQuest is a project management tool built specifically for small indie game teams working without a dedicated project manager. It models game development asset pipelines as connected task nodes, surfaces dependency blockers automatically, and warns teams when new tasks threaten their milestone deadlines.

## Features

1. **Visual Node Map** — Connect tasks visually (e.g., `3D Rig -> Animation -> Engine Import`) so downstream tasks are automatically marked as blocked until their prerequisites are complete.
2. **Scope Guard** — Evaluates task additions against target deadline risks and flags feature creep early before milestones slip.
3. **Git Trigger** — Parses commit message tags (e.g., `[done: task-id]`) to auto-complete matching task nodes directly from your Git workflow.

## Tech Stack

- **Framework:** Blazor Web App on .NET 8 (C#)
- **Render Mode:** Interactive Server
- **Node Editor (Planned):** [Blazor.Diagrams](https://github.com/Blazor-Diagrams/Blazor.Diagrams) (`Z.Blazor.Diagrams`)

## Project Structure

NodeQuest is organized using a **Vertical Slice Architecture** by feature rather than technical layer. Each feature slice owns its pages, components, models, services, and DI registration extension method, and slices do not reference each other directly. Shared domain types, layout components, and cross-cutting infrastructure live in `Shared/`.

```text
NodeQuest/
├── Features/
│   ├── Projects/        # Create, list, and open game projects
│   ├── NodeMap/         # Task nodes, connections, and dependency blocking
│   ├── ScopeGuard/      # Scope and deadline risk calculation
│   └── GitTrigger/      # Commit tag parsing and auto-complete
├── Shared/
│   ├── Components/      # App shell, routing, layout, and common UI
│   ├── Models/          # Shared domain types
│   └── Infrastructure/  # Data access and shared DI setup
├── Program.cs
└── NodeQuest.csproj
```

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Run Locally

```bash
dotnet restore
dotnet run
```

## Roadmap

- [ ] **Projects** — Create, list, and open indie game projects with target deadlines
- [ ] **Visual Node Map** — Interactive node graph with `Blazor.Diagrams` and automatic dependency blocking
- [ ] **Scope Guard** — Deadline risk scoring and early feature creep alerts
- [ ] **Git Trigger** — Commit message tag parser (`[done: task-id]`) and task auto-completion

## Author

**Kurt Justin J. Malubay**, BSCS 3-F1
