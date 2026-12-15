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

The API uses EF Core InMemory with seeded data by default in Development. To use local PostgreSQL (including DBeaver access), set `Database__Provider=Postgres` and `ConnectionStrings__Minto=Host=localhost;Port=5432;Database=minto;Username=minto;Password=minto`; the API creates and seeds the database on startup. See `docs/guides/00-run-locally.md` for the Compose command and DBeaver settings.

## Store manager and staff accounts

Manager and employee credentials are persisted as PBKDF2 password hashes. For a production deployment, configure `Jwt__SigningKey` (at least 32 bytes) and provision the first manager with `Identity__BootstrapManagerEmail`, `Identity__BootstrapManagerPassword` (at least 12 characters), and optional `Identity__BootstrapManagerName`. Startup creates that manager once; later password changes are managed through the identity/account workflows. The development-only sample identities remain available only when the API runs in Development.

### Production Central Admin sign-in

Central Admin uses the Keycloak OpenID Connect authorization-code flow with PKCE. Production startup is blocked unless these settings are configured:

- `Keycloak__Authority`: the realm issuer URL using HTTPS.
- `Keycloak__Audience`: the API audience configured on admin access tokens.
- `Keycloak__AdminClientId`: a public Keycloak client for the admin web app, with standard authorization-code flow and PKCE S256 enabled.
- `Keycloak__AdminRedirectUri`: the exact HTTPS admin app callback URI, registered on that client.
- `AdminMfa__RequiredAcr`: the exact ACR value emitted in both the ID token and admin access token after MFA.
- `Cors__AllowedOrigins`: include the admin app HTTPS origin.

The Keycloak import at `compose/keycloak/minto-realm.json` provisions the `minto` realm, PKCE S256 public admin client, API audience, Admin role, TOTP policy, and default TOTP enrollment action. Compose imports it for local development. For production, use a dedicated realm, change the admin redirect URI and origin to the deployed HTTPS URL, keep the admin client public with PKCE, enforce the browser flow's OTP step, and assign the Admin role only to named operator accounts. The client emits `urn:minto:admin:mfa` as `acr`; the API and browser both require that exact value. Keycloak's default browser flow uses a conditional OTP subflow, so the realm's required TOTP enrollment action must remain enabled; administrators cannot complete first sign-in without configuring TOTP. Existing production realms must be updated by the identity administrator and existing admin accounts must enroll before cutover. Do not use the Compose bootstrap credentials in production.

Product image files upload to S3 with content-type sniffing, 10 MB size limits, random object keys, and catalog metadata. Production uses a private bucket and an HTTPS CDN/public base URL (`Media__PublicBaseUrl`) while API credentials should come from the AWS workload role. Grant the API role `s3:PutObject` and `s3:DeleteObject` only on the bucket's `product-images/*` prefix; grant the CDN origin identity read-only `s3:GetObject`, keep S3 Block Public Access enabled, and set the CDN origin path to the same bucket. The API deletes the stored object when an image is removed. Local Compose uses MinIO with development-only credentials and a public-read bucket; it is not a production configuration.

### Stripe refunds, Connect onboarding, payouts, and webhooks

Stripe server operations use `Stripe__SecretKey`; production startup requires a live key, `Stripe__WebhookSecret`, HTTPS customer and admin app origins (`Stripe__CheckoutBaseUrl`, `Stripe__ConnectReturnBaseUrl`), and `Stripe__ConnectPayoutsEnabled=true` after the Connect account is ready. Set `Stripe__RiderConnectReturnBaseUrl` to the rider app's HTTPS origin to enable hosted bank-account setup from the rider app. `Stripe__ConnectAccountCountry` controls the country requested for newly onboarded partner accounts. Online checkout creates a Stripe-hosted Checkout Session for the exact server-calculated INR order total. The browser returns through a server-verified completion endpoint, while signed webhooks can update payment state when the browser does not return. Refund approval calls Stripe's Refund API against the verified PaymentIntent, uses a stable idempotency key, and stores the Stripe refund ID/status. Central Admin and riders can create Express connected accounts and hosted onboarding links; rider payout requests are based on completed delivery pay for the previous UTC day or complete UTC week. Payout execution records a platform transfer to the connected account followed by a connected-account payout, uses stable idempotency keys, and exposes period history and retry. Configure the Stripe webhook at `POST /api/v1/webhooks/stripe` for payment intent success/failure, refund updates, connected-account updates, and payout updates/paid/failed/canceled. Signature checks, a five-minute timestamp tolerance, event de-duplication, and audit history are implemented.

Before approving a refund, an admin must link a Checkout Session whose signed-in Stripe record is paid in INR, matches the order amount, and carries the matching `MINTO_order_id` metadata. This prevents arbitrary payment IDs from being refunded. Stripe Connect payouts require completed partner onboarding, payout capability, and available funds. Set `Stripe__ConnectPayoutsEnabled` only after the platform, connected account country, webhook endpoint and payout policy are configured. The API does not collect or store card details.

### Central Admin geography, operations and access

Central Admin can create and manage city records and service zones. A service zone is a closed GeoJSON `Polygon` in `[longitude, latitude]` order and is assigned to an active city and store. The map editor is centered on the serving store; order creation and both serviceability lookup endpoints use the same polygon containment calculation. Once a store has configured zones, inactive zones and inactive cities do not serve orders; stores without configured zones retain their legacy radius coverage. Dark stores have a separate operations control for open state, hours, maximum active orders, assigned manager and coverage radius. Picker/manager workspaces support account creation, store assignment and picker incentive configuration.

The permission catalog is enforced on manager and picker feature APIs. Manager and picker baseline grants are seeded by migration and can be changed in Access & Audit; changes take effect on the next request. Admin role permissions remain protected from being delegated through this editor. Store-specific price overrides are applied to order totals, and deleting an override restores the global product price. Campaign records support an audience, optional coupon and budget with redemption/order counts. A coupon can be linked to only one campaign; checkout and coupon validation enforce the campaign schedule and audience. `NewCustomers` means no prior non-cancelled order, `ReturningCustomers` means at least one order in the last 30 days, and `InactiveCustomers` means an earlier non-cancelled order but none in the last 30 days. Analytics supports an inclusive date range and an optional store filter.

For a production Keycloak realm, run `compose/keycloak/enforce-admin-mfa.sh` from an environment with `kcadm.sh`, `jq`, the production realm, and a realm-administrator credential supplied through secret environment variables. It verifies and sets the Browser flow's OTP execution to `REQUIRED` and queues TOTP enrollment for current Admin-role users who lack an OTP credential. Verify administrators have enrolled before issuing production admin access. The API rejects admin tokens without the configured ACR assurance claim.

The store manager Staff screen creates branch-assigned employee accounts for Picker, Store Staff, and Supervisor roles. It supports profile edits, password resets, and access deactivation/reactivation. Staff login uses the same `/api/v1/identity/login` endpoint as the manager app.
