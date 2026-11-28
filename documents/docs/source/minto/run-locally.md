# Run Minto locally

**Purpose:** run the current Minto implementation locally.
**Audience:** developers and QA.
**Prerequisites:** .NET 10 SDK (current checked-in project), Node 20+, and Docker Desktop for optional infrastructure.

> **Locked target stack versus current checkout:** the requested target is .NET 8 and five React + Vite + TypeScript apps. The current backend project targets `net10.0`, and the current frontend checkout has one Vite app. This guide describes the checkout as it exists; align these before calling it compliant with the target architecture.

```powershell
dotnet run --project backend/src/Minto.Api --urls http://localhost:5080
cd frontend/apps/minto
npm install
npm run dev
```

Development uses EF Core InMemory and seeded users. Run infrastructure with `docker compose -f backend/compose/docker-compose.yml up -d postgres rabbitmq valkey keycloak` when needed. The optional services are not required for the seeded Development flow.

Verify with `dotnet build backend/src/Minto.Api/Minto.Api.csproj`, `dotnet test backend/tests/Minto.Api.Tests/Minto.Api.Tests.csproj`, and `npm run build` in `frontend/apps/minto`. Current tests use EF Core InMemory; they do not prove PostgreSQL transaction or concurrency behavior.

**Next steps:** [API contract](api-contract.md) · [Architecture](architecture.md) · [Testing](testing.md)
