# Backend modules and five applications

**Purpose:** define bounded responsibilities, ownership, and app-to-module usage for the Minto modular monolith.
**Audience:** product, frontend, backend, QA.
**Prerequisites:** [Architecture](architecture.md), [API contract](api-contract.md), [Data model](data-model.md).

## Backend module boundaries

| Module | Responsibility | Owns / writes | Main consumers |
|---|---|---|---|
| Auth and Users | OTP/session identity, profiles, roles | Users, OTP challenges, login history, role assignments | All apps |
| Catalog | Product/category/SKU and media metadata | Products, categories, barcode metadata | Customer, picker, manager, admin |
| Inventory | Store stock, reservations, stock adjustments | Inventory, batches, transactions, reservations | Customer, picker, manager, admin |
| Pricing and Cart | Store pricing, cart lines, fee/coupon calculation | Price history, carts, cart lines, coupon application | Customer, manager, admin |
| Orders | Order creation, lifecycle, status history, cancellation rules | Orders, items, events, idempotency records | All apps |
| Payments and Wallet | Provider payment, refund request, wallet ledger | Payment attempts/events, wallet, immutable ledger | Customer, admin, finance operations |
| Delivery Dispatch | Store allocation, partner offers, assignment and tracking | Delivery task, offers, partner live-location index | Partner, manager, customer, admin |
| Notifications | Push/SMS/email delivery and retries | Notification records, outbox/delivery state | All apps |
| Analytics | Operational and business aggregates | Read models/snapshots only; no authority over transactions | Manager, admin |
| Admin | Stores, zones, users, campaigns, RBAC oversight | Admin-managed catalog and configuration, audit records | Admin, manager |

The current code groups endpoints under Identity, Commerce, Operations, Features, Data, Domain, and Infrastructure. The table is the target bounded-context organization; do not claim every listed module is presently isolated or fully implemented.

## Application responsibility map

### Customer PWA

Purpose: browse and purchase from a serviceable store. Responsibilities: login, address, catalog/search, cart, checkout, order status, support and rating. Reads Catalog/Inventory/Pricing; writes Cart/Orders/Payments; subscribes to authorized order status. Prerequisites: customer policy and own-resource checks. Next: [Customer workflow](customer-workflow.md), [API](api-contract.md).

### Delivery partner PWA

Purpose: accept and complete authorized delivery work. Responsibilities: onboarding/KYC status, availability, offer response, navigation handoff, pickup/delivery proof, earnings/support. Reads assigned DeliveryDispatch tasks; writes availability/location and legal task transitions. Next: [Operations workflow](operations.md), [Security](security.md).

### Picker PWA

Purpose: accurately pick and pack orders for one assigned store. Responsibilities: queue, assigned pack list, barcode verification, stock-out/replacement review, quality check, bag handover. Reads assigned Orders/Catalog; writes picking and packing task state. Next: [Operations workflow](operations.md), [Flows](flows.md).

### Store manager web dashboard

Purpose: coordinate one or more authorized stores. Responsibilities: order board, inventory adjustments, staff/shift oversight, store metrics, timing and partner coordination. Reads Orders, Inventory, DeliveryDispatch, Analytics; writes only store-scoped operations. Store scoping must be enforced on the server. Next: [Operations](operations.md), [MVP roadmap](mvp-roadmap.md).

### Admin web panel

Purpose: platform-wide configuration and supervision with least privilege. Responsibilities: stores/zones, users, catalog, order support, refunds/disputes, promotions, analytics and role assignment. Writes privileged modules with audit reason and reviewer controls. Next: [Security](security.md), [Deployment](deployment-and-operations.md).

## Dependency rules

1. Apps use API contracts, never direct database access.
2. A module writes its owned data; other modules call its application interface or consume an event.
3. Cross-module changes that must be atomic stay in one database transaction and explicit application use case.
4. Integrations are behind interfaces and feature flags; optional RabbitMQ/Valkey/Keycloak outages have documented fallbacks.
5. Outbox events contain identifiers and minimal data; consumers re-read authorized/current records.

## Next steps

- [Architecture](architecture.md) · [Data model](data-model.md) · [API contract](api-contract.md) · [Flows](flows.md)
