# Getting started

**Purpose:** give contributors a reproducible local path into the Minto workspace.
**Audience:** developers, QA, technical writers.
**Prerequisites:** Windows/PowerShell or compatible shell, Git, .NET 10 SDK for this checkout, Node.js 20+, npm, optional Docker Desktop. The intended stack target is .NET 8; current repository targets .NET 10 and needs alignment before release.

## 1. Start the API

From the repository root:

```powershell
dotnet restore backend/Minto.sln
dotnet run --project backend/src/Minto.Api --urls http://localhost:5080
```

The Development profile uses EF Core InMemory and seeded demo users. Data resets on API restart. Swagger is at `http://localhost:5080/swagger`; health is at `http://localhost:5080/health`.

## 2. Start the current frontend

```powershell
cd frontend/apps/minto
npm install
npm run dev:source
```

Open the printed Vite URL (normally `http://localhost:5173`). The checkout currently contains one Vite app with role-oriented surfaces, not five separately built apps. The target five-app workspace is documented in [Architecture](architecture.md) and [Modules and apps](modules-and-apps.md).

## 3. Run optional infrastructure

```powershell
docker compose -f backend/compose/docker-compose.yml up -d postgres rabbitmq valkey keycloak
```

Use PostgreSQL for relational integration testing. RabbitMQ, Valkey, and Keycloak are optional and should only be enabled when corresponding configuration and health checks are set. Do not assume bringing containers up automatically enables production-grade provider wiring.

## 4. Local configuration

Use `backend/.env.example` as a reference. Current API uses `ConnectionStrings:Minto`, `Jwt:SigningKey`, `Keycloak:Authority`/`Audience`, `Cors:AllowedOrigins`, `RabbitMq:Host`, and frontend `VITE_API_URL`. Store secrets in local environment/user secrets; never commit `.env` values. Development OTP is a fixed demo code and must never be enabled in production.

## 5. Verify

```powershell
dotnet test backend/Minto.sln
cd frontend/apps/minto
npm run build
```

Tests currently exercise InMemory behavior. PostgreSQL transaction/migration/concurrency integration tests are required before pilot deployment.

## 6. Seeded identities

Development-only accounts and demo password are documented in the existing local guide/README. Use synthetic data only. Do not copy demo credentials into production or test against real customer PII.

## Next steps

- [Run locally](run-locally.md) · [API](api-contract.md) · [Testing](testing.md) · [Deployment](deployment-and-operations.md)
