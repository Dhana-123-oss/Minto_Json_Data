# Minto architecture

**Purpose:** explain the target platform boundaries and current implementation shape.
**Audience:** product, frontend/backend engineers, QA, platform operations.
**Prerequisites:** [Product overview](product-overview.md), [Modules and apps](modules-and-apps.md), [.NET run guide](run-locally.md).

## System context

Minto is a role-based quick-commerce platform. Five separate React + Vite + TypeScript web applications communicate with one ASP.NET Core API. The API is a modular monolith: one deployable backend with bounded business modules. PostgreSQL is the durable production store; EF Core InMemory is only for local development/unit tests. RabbitMQ, Valkey, and Keycloak are optional integrations behind configuration/feature flags. SignalR supports operational and customer live updates.

```mermaid
C4Context
    title Minto system context
    Person(customer, "Customer", "Browses, orders, tracks, rates")
    Person(partner, "Delivery partner", "Accepts and completes delivery")
    Person(picker, "Picker", "Picks, checks, packs and hands over")
    Person(manager, "Store manager", "Runs store and staff operations")
    Person(admin, "Platform admin", "Manages platform-wide configuration")
    System(minto, "Minto Platform", "Five React PWAs + ASP.NET Core modular monolith")
    System_Ext(payments, "Razorpay", "Payment authorization and refunds")
    System_Ext(messaging, "SMS / FCM / Email", "OTP and notifications")
    Rel(customer, minto, "Uses HTTPS and SignalR")
    Rel(partner, minto, "Uses HTTPS and SignalR")
    Rel(picker, minto, "Uses HTTPS and SignalR")
    Rel(manager, minto, "Uses HTTPS and SignalR")
    Rel(admin, minto, "Uses HTTPS")
    Rel(minto, payments, "Verifies payment/refund")
    Rel(minto, messaging, "Sends OTP and notifications")
```

## Container view

```mermaid
C4Container
    title Minto containers
    Person(users, "Customer, picker, partner, manager, admin")
    System_Boundary(platform, "Minto") {
        Container(customer, "Customer PWA", "React/Vite/TypeScript", "Browse, cart, checkout, tracking")
        Container(partner, "Partner PWA", "React/Vite/TypeScript", "Availability, dispatch, delivery")
        Container(picker, "Picker PWA", "React/Vite/TypeScript", "Pick, scan, pack, handover")
        Container(manager, "Manager web", "React/Vite/TypeScript", "Store operations")
        Container(admin, "Admin web", "React/Vite/TypeScript", "Platform administration")
        Container(api, "API", "ASP.NET Core .NET 8 target", "REST, SignalR, business rules")
        ContainerDb(pg, "PostgreSQL", "PostgreSQL", "Transactional records")
        ContainerQueue(queue, "RabbitMQ optional", "AMQP", "Async integration events")
        ContainerDb(cache, "Valkey optional", "Redis protocol", "Cache and ephemeral live location")
    }
    Rel(users, customer, "Customer role")
    Rel(users, partner, "Delivery partner role")
    Rel(users, picker, "Picker role")
    Rel(users, manager, "Store manager role")
    Rel(users, admin, "Admin role")
    Rel(customer, api, "HTTPS + SignalR")
    Rel(partner, api, "HTTPS + SignalR")
    Rel(picker, api, "HTTPS + SignalR")
    Rel(manager, api, "HTTPS + SignalR")
    Rel(admin, api, "HTTPS")
    Rel(api, pg, "EF Core")
    Rel(api, queue, "Outbox publisher when enabled")
    Rel(api, cache, "Cache/location when enabled")
```

> The C4 Mermaid syntax is kept in Markdown source. The current offline site builder renders ordinary Markdown/tables and preserves code blocks; diagram rendering needs to be added to the build before diagrams appear as rendered graphics in generated HTML.

## Current implementation versus target

| Area | Repository today | Target/remaining |
|---|---|---|
| Backend | ASP.NET Core API, modular feature folders, EF Core, SignalR | Align target framework to locked .NET 8; retain modular monolith boundary. |
| Frontend | One Vite app with customer/staff workspace surfaces | Split into five independently built role apps and shared packages. |
| Database | InMemory for Development; Npgsql configured outside Development; SQL reference exists | Add migration lifecycle and PostgreSQL CI/integration coverage. |
| Authentication | Development seeded login and demo OTP; Keycloak validation seam | Production OTP/JWT refresh lifecycle, policies and resource authorization. |
| Dispatch | Store/rider entities and assignment operations | Nearest eligible store/partner algorithm, offers/expiry/race-safe acceptance. |
| Payments | Payment and refund records/endpoints exist | Razorpay verified webhooks, reconciliation, immutable wallet ledger. |

Do not advertise .NET 8 as the current build target until `backend/src/Minto.Api/Minto.Api.csproj` and dependencies are aligned: the inspected project currently targets `net10.0`. Likewise, docs call for five React PWAs, while the current frontend tree contains one `frontend/apps/minto` app.

## Module boundaries and dependencies

The target modules are Auth, Users, Catalog, Inventory, Pricing, Cart, Orders, Payments, Wallet, DeliveryDispatch, Notifications, Analytics, and Admin. See [Modules and apps](modules-and-apps.md). Modules own writes and expose application-level operations; apps do not access the database. Keep one transaction for order creation + stock reservation; publish external notifications through a durable outbox after commit.

## SignalR topology

One SignalR hub is hosted by the API. Authenticated connections must be assigned server-validated groups for user, store, and order scope. Send minimal identifiers/status, then have clients refetch current authorized details through REST. Current hub `/hubs/tracking` exposes `SubscribeToOrder(Guid)` and current transition handling broadcasts `order.updated`; group authorization needs hardening before production.

```mermaid
flowchart LR
    API[ASP.NET Core API] --> Hub[SignalR tracking hub]
    Hub -->|authorized order status| Customer[Customer PWA]
    Hub -->|store queue update| Manager[Manager web]
    Hub -->|assigned work update| Picker[Picker PWA]
    Hub -->|offer/status update| Partner[Partner PWA]
    Customer -->|REST resync| API
    Manager -->|REST resync| API
```

## Next steps

- [Modules and apps](modules-and-apps.md) · [Data model](data-model.md) · [API contract](api-contract.md) · [Deployment](deployment-and-operations.md)
