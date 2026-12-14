# Run the Minto backend locally

## Prerequisites

- .NET 10 SDK
- Docker Desktop only when using Compose infrastructure
- PowerShell or another shell

## Start the API

From the workspace root `D:\Minto`:

```powershell
dotnet run --project backend/src/Minto.Api --urls http://localhost:5080
```

Development uses EF Core InMemory and seeds products, inventory, and development users automatically. Open Swagger at <http://localhost:5080/swagger> and health at <http://localhost:5080/health>.

### Use PostgreSQL locally (for DBeaver)

Start the PostgreSQL service from the workspace root:

```powershell
docker compose -f backend/compose/docker-compose.yml up -d postgres
```

In the same PowerShell window, select PostgreSQL for the Development API and run it:

```powershell
$env:Database__Provider = 'Postgres'
$env:ConnectionStrings__Minto = 'Host=localhost;Port=5432;Database=minto;Username=minto;Password=minto'
dotnet run --project backend/src/Minto.Api --urls http://localhost:5080
```

The Development API creates the schema and seeds initial records on first start. PostgreSQL keeps the data across API restarts. For DBeaver, create a PostgreSQL connection with host `localhost`, port `5432`, database `minto`, username `minto`, and password `minto`.

These Compose credentials are for local development only. When finished, stop the database with `docker compose -f backend/compose/docker-compose.yml stop postgres`.

## Start optional infrastructure

```powershell
docker compose -f backend/compose/docker-compose.yml up -d postgres rabbitmq valkey keycloak minio minio-init
```

RabbitMQ and Keycloak become active integrations only when their configuration values are provided. The Compose Keycloak realm is a local-only development import with TOTP enrollment. MinIO stores local product image uploads; its credentials and public-read policy must not be reused in production.

## Validate the backend

```powershell
dotnet build backend/Minto.sln
dotnet test backend/Minto.sln
```

## Troubleshooting

| Symptom | Check |
|---|---|
| API starts but no products appear | Confirm the Development environment and seeded startup completed. |
| `401 Unauthorized` | Log in through `POST /api/v1/identity/login` and send the returned bearer token. |
| Transition rejected | The requested status is not the next valid state, or the role/pickup code is invalid. |
| PostgreSQL connection failure | Confirm the Compose `postgres` service is running, `Database__Provider=Postgres`, and `ConnectionStrings__Minto` uses host `localhost` for API processes running on Windows. |
