# MINTO Grocery Delivery MVP

Minto is a runnable grocery ordering workflow with a modular ASP.NET Core API and responsive React customer UI. The core business flow is real: product catalog → cart checkout → transactional inventory reservation → order state machine → picker/rider transitions → pickup verification → delivery and COD completion.

## Run locally

Requirements: .NET 10 SDK and Node 20+. Docker Desktop is required for PostgreSQL, RabbitMQ, Valkey, and Keycloak.

1. `docker compose -f compose/docker-compose.yml up -d postgres rabbitmq valkey keycloak`
2. `dotnet run --project src/Minto.Api --urls http://localhost:5080`
3. In another terminal: `cd web; npm install; npm run dev`
4. Open `http://localhost:5173`. Swagger is at `http://localhost:5080/swagger` and health is at `/health`.

For a zero-dependency local smoke test, Development uses EF Core InMemory automatically. The supported containerized path is PostgreSQL via Compose.

## API

`GET /api/v1/commerce/products`, `GET/PUT/DELETE /api/v1/commerce/cart`, `POST /api/v1/commerce/orders`, `GET /api/v1/commerce/orders`, `GET /api/v1/commerce/orders/{id}`, and the guarded transition routes.

Operational APIs are `/api/v1/operations/picker/queue`, `/api/v1/operations/picker/orders/{id}/transition`, `/api/v1/operations/rider/queue`, `/api/v1/operations/rider/orders/{id}/transition`, and `/api/v1/operations/admin/summary`. The web app exposes customer, picker, rider, and admin consoles from the same responsive Minto shell.

Transitions are guarded by the domain state machine: Placed → Picking → Picked → Packed → ReadyForPickup → Assigned → Accepted → OutForDelivery → Delivered. Inventory reservation happens inside the order creation transaction. COD is completed on delivery. The pickup code is generated when the order is ready and verified when moving to out-for-delivery.

Set `RabbitMq:Host` to enable the hosted outbox publisher. Set `Keycloak:Authority` and `Keycloak:Audience` to enable JWT bearer authentication. Without those settings, development mode remains runnable with seeded data and the in-memory provider; production uses PostgreSQL.

## Login roles

Development login is available at `POST /api/v1/identity/login`. Use the frontend login screen or these local accounts (all use password `Minto@123`): `customer@minto.local`, `picker@minto.local`, `rider@minto.local`, and `admin@minto.local`. Customer accounts can shop and track orders; picker accounts operate the picking queue; rider accounts operate assignment, pickup verification, and delivery; admins can access all operational consoles and the dashboard. Configure Keycloak to replace the development login adapter in production.

## Structure

`src/Minto.Api` contains domain models, EF persistence, CQRS commands/handlers, REST endpoints, OpenAPI, health checks, seed data, SignalR, and the transactional workflow. `web` is the responsive Minto shell with customer, picker, rider, and admin views. `compose` contains local infrastructure. `tests` contains domain and order-creation tests.

## Production hardening roadmap

The current local adapter provides development JWT login, while Keycloak JWT validation and RabbitMQ publishing activate through configuration. Valkey is provisioned by Compose but is not required by the local adapter. The checked-in SQL migration is the PostgreSQL schema reference; EF migration generation and Testcontainers/API/e2e automation remain follow-up hardening work. The MVP fails closed on invalid transitions and never fabricates inventory or payment success.
