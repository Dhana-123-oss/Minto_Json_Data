# Deployment and operations

**Purpose:** explain the current local and production-target deployment model, configuration, and operational readiness.
**Audience:** platform engineers, developers, operations, release owners.
**Prerequisites:** [Architecture](architecture.md), [Security](security.md), [Run locally](run-locally.md).

## Environment matrix

| Environment | Identity | Database | Optional services | Data policy |
|---|---|---|---|---|
| Local Development | Seeded login/demo OTP only | EF Core InMemory | Compose PostgreSQL, RabbitMQ, Valkey, Keycloak as needed | Synthetic data only; resets on process restart |
| CI | Test identities | InMemory for unit tests; PostgreSQL service for integration tests (to add) | Test doubles or service containers | Disposable; no production secrets |
| Staging | Production-like identity/provider sandboxes | PostgreSQL | Feature-flagged queue/cache integrations | Synthetic or approved masked data |
| Production | Approved OTP/JWT or Keycloak configuration | PostgreSQL with reviewed migrations/backups | Enabled only with health checks, alerts, and fallback | Least privilege, retention, audit |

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

## CI/CD target

GitHub Actions should restore/build/test the backend, lint/typecheck/build each Vite app, run PostgreSQL migrations and integration tests, scan dependencies/secrets, and publish immutable artifacts only from protected branches/tags. Deploy to staging first; apply reviewed migrations as a controlled release step; run health/smoke checks; promote or roll back application artifacts using a documented database-compatible strategy.

## Production hardening checklist

- Replace the development JWT signing key.
- Enable Keycloak and validate issuer, audience, HTTPS, and token lifetime.
- Use PostgreSQL migrations rather than `EnsureCreated`.
- Configure RabbitMQ credentials and monitor unpublished outbox messages.
- Add Valkey-backed idempotency and cache policies where required.
- Add API integration, browser, and deployment smoke tests.
- Remove development login accounts and demo credentials.
- Provision private object storage/CDN for catalog media and restricted KYC files; use short-lived authorized URLs.
- Add Sentry/OpenTelemetry and metrics/dashboards/alerts for API errors, DB saturation, outbox lag, payment failures, and order SLA.
- Define backups, restore objectives, on-call escalation, and incident runbooks before live launch.

**Next steps:** [Security](security.md) · [Testing](testing.md) · [MVP roadmap](mvp-roadmap.md)
