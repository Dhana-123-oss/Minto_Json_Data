# Minto API

The Minto API is a modular ASP.NET Core application. Feature slices are grouped by business boundary: `Identity`, `Commerce`, `Operations`, `Data`, `Domain`, `Features`, and `Infrastructure`.

`Minto.sln` is the single canonical solution for the backend; it includes both the API and its tests. From the `backend` directory, build and test through that solution:

```powershell
dotnet build Minto.sln
dotnet test Minto.sln
```

Development defaults to EF Core InMemory; set `Database__Provider=Postgres` with `ConnectionStrings__Minto` to use local PostgreSQL and persist data for tools such as DBeaver. Production uses PostgreSQL, RabbitMQ outbox publishing, and Keycloak JWT validation.
