# Backend structure

`Minto.sln` is the canonical solution. The backend is split into projects by responsibility so the existing API can keep its routes while domain rules and order handlers live outside the web host.

```text
backend/
├── src/
│   ├── Minto.Api/            HTTP endpoints, authentication, SignalR hub, API composition
│   ├── Minto.Application/    Use cases, commands, handlers, and application ports
│   ├── Minto.Domain/         Core entities and domain types
│   └── Minto.Infrastructure/ EF Core context, database providers, seed data, messaging
└── tests/
    └── Minto.Api.Tests/      API and workflow coverage
```

## Dependency direction

- `Minto.Domain` has no project dependencies.
- `Minto.Application` depends on `Minto.Domain` and declares the persistence and realtime interfaces its handlers need.
- `Minto.Infrastructure` implements those interfaces and depends on Application and Domain.
- `Minto.Api` composes the other projects and owns HTTP and SignalR adapters.
- `Minto.Api.Tests` exercises the existing public API and workflows.

This is an incremental separation: API endpoints that already use EF Core continue to do so, preserving routes and behavior. New use cases belong in Application; persistence/provider code belongs in Infrastructure. The frontend remains a single multi-role Vite app under `frontend/apps/minto` because the current repository does not contain separate customer, picker, rider, or admin clients.

## Local run

From the repository root:

```powershell
dotnet run --project backend/src/Minto.Api --urls http://localhost:5080
```

The API uses EF Core InMemory with seeded data in Development.
