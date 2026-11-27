# Deployment and operations

## Local infrastructure

The Compose file provisions PostgreSQL, RabbitMQ, Valkey, and Keycloak. Development does not require all services: the API can run with EF Core InMemory and the built-in development login.

```powershell
docker compose -f backend/compose/docker-compose.yml up -d postgres rabbitmq valkey keycloak
```

## Configuration switches

| Setting | Effect |
|---|---|
| `ConnectionStrings:Minto` | Required PostgreSQL connection outside Development; no built-in password fallback |
| `Jwt:SigningKey` | Optional non-Keycloak JWT signing key; outside Development it must be supplied securely and contain at least 32 bytes |
| `Keycloak:Authority` / `Keycloak:Audience` | Enables Keycloak JWT validation; the authority must use HTTPS outside Development |
| `Cors:AllowedOrigins` | Required comma-separated HTTPS web origins outside Development (for example `https://shop.example.com,https://ops.example.com`); paths and wildcards are rejected |
| `RabbitMq:Host` | Enables the hosted outbox publisher |
| `VITE_API_URL` | Sets the frontend API base URL |

Set secrets with the deployment platform's secret manager or environment variables; never commit them. The current built-in login and fixed development OTP are available only in Development. Production login remains unavailable until a production identity-provider flow is integrated. Production startup also requires reviewed EF Core migrations; none are currently checked in, so production startup is intentionally blocked rather than creating an unmigrated schema or seeding demo data.

## Health and diagnostics

- Health endpoint: `/health`
- API documentation: `/swagger` in Development
- Real-time tracking endpoint: `/hubs/tracking`
- Build API: `dotnet build backend/src/Minto.Api/Minto.Api.csproj`
- Test API: `dotnet test backend/tests/Minto.Api.Tests/Minto.Api.Tests.csproj`
- Build web: `npm run build` in `frontend/apps/minto`

## Production hardening checklist

- Replace the development JWT signing key.
- Enable Keycloak and validate issuer, audience, HTTPS, and token lifetime.
- Use PostgreSQL migrations rather than `EnsureCreated`.
- Configure RabbitMQ credentials and monitor unpublished outbox messages.
- Add Valkey-backed idempotency and cache policies where required.
- Add API integration, browser, and deployment smoke tests.
- Remove development login accounts and demo credentials.
