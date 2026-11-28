# Minto API

The Minto API is a modular ASP.NET Core application. Feature slices are grouped by business boundary: `Identity`, `Commerce`, `Operations`, `Data`, `Domain`, `Features`, and `Infrastructure`.

`Minto.sln` is the single canonical solution for the backend; it includes both the API and its tests. From the `backend` directory, build and test through that solution:

```powershell
dotnet build Minto.sln
dotnet test Minto.sln
```

Development uses EF Core InMemory. Production can use PostgreSQL, RabbitMQ outbox publishing, and Keycloak JWT validation.
