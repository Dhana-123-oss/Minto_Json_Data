# Minto data model

**Purpose:** document the current EF Core model and the production-target relational schema boundaries.
**Audience:** backend engineers, data/platform engineers, QA.
**Prerequisites:** [Architecture](architecture.md), [API contract](api-contract.md), [Deployment](deployment-and-operations.md).

## Model status

The current `MintoDbContext` contains commerce, operational, staff, support, and administration entities. The SQL file at `documents/docs/source/minto-initial-schema.sql` is a reference, not evidence that production migrations have been applied. The schema below is a target logical model: before production use, reconcile it against the EF model, implement EF migrations, and run PostgreSQL integration tests. Current models use `decimal` for money; the target should use explicit precision and currency (or integer minor units) consistently.

## Entity relationships (target)

```mermaid
erDiagram
    USERS ||--o| CUSTOMER_PROFILES : has
    USERS ||--o| DELIVERY_PARTNERS : has
    USERS ||--o| PICKERS : has
    USERS ||--o| MANAGER_PROFILES : has
    USERS ||--o{ USER_ROLES : assigned
    ROLES ||--o{ USER_ROLES : grants
    USERS ||--o{ ADDRESSES : owns
    ZONES ||--o{ STORES : contains
    STORES ||--o{ STORE_STAFF : assigns
    USERS ||--o{ STORE_STAFF : staffs
    CATEGORIES ||--o{ PRODUCTS : groups
    PRODUCTS ||--o{ PRODUCT_VARIANTS : has
    STORES ||--o{ INVENTORY : stocks
    PRODUCT_VARIANTS ||--o{ INVENTORY : tracks
    USERS ||--o{ CARTS : owns
    CARTS ||--o{ CART_ITEMS : contains
    USERS ||--o{ ORDERS : places
    STORES ||--o{ ORDERS : fulfills
    ADDRESSES ||--o{ ORDERS : destination
    ORDERS ||--|{ ORDER_ITEMS : contains
    ORDERS ||--o{ ORDER_STATUS_EVENTS : history
    ORDERS ||--o{ INVENTORY_RESERVATIONS : reserves
    ORDERS ||--o{ PAYMENTS : payment_attempts
    PAYMENTS ||--o{ PAYMENT_EVENTS : events
    USERS ||--o| WALLETS : owns
    WALLETS ||--o{ WALLET_TRANSACTIONS : ledger
    ORDERS ||--o| PICKING_TASKS : picked_for
    PICKERS ||--o{ PICKING_TASKS : assigned
    ORDERS ||--o| DELIVERY_TASKS : delivered_by
    DELIVERY_PARTNERS ||--o{ DELIVERY_TASKS : assigned
    DELIVERY_TASKS ||--o{ DELIVERY_LOCATION_EVENTS : location
    ORDERS ||--o{ RATINGS : receives
    USERS ||--o{ NOTIFICATIONS : receives
    USERS ||--o{ AUDIT_LOGS : acts
```

## Table catalog

| Table (logical target) | Key columns and purpose |
|---|---|
| `users` | `id`, unique phone/email, display name, status, timestamps. Shared identity record. |
| `customer_profiles` | `user_id`, referral code, referred-by user. |
| `delivery_partners` | `user_id`, KYC/availability/suspension status, rating summary. Restrict KYC access. |
| `pickers`, `manager_profiles` | Role-specific status; store membership is a separate scoped relation. |
| `roles`, `permissions`, `user_roles`, `role_permissions` | RBAC definitions and assignments, with optional store scope. |
| `addresses` | User, label, address, coordinates, instructions, default indicator. |
| `zones`, `stores` | Service zone polygon and store address/coordinates, hours, status. |
| `store_staff` | Store/user/role/status assignment; unique store/user pair. |
| `categories`, `products`, `product_variants` | Catalog hierarchy, display details, SKU/barcode/unit and tax attributes. |
| `product_prices` | Store/variant price with currency and effective interval; preserve price history. |
| `inventory` | Store/variant on-hand and reserved quantities; unique pair; available is their difference. |
| `inventory_transactions` | Append-only signed quantity adjustments with reason, reference, actor, timestamp. |
| `carts`, `cart_items` | Customer cart and variant quantities; unique product/variant per cart. Checkout must revalidate. |
| `orders` | Customer/store/address, status, fee/discount/tax totals, currency, idempotency key and lifecycle times. |
| `order_items` | Order-time product/SKU/name/unit/price/tax snapshots, quantity, and line totals. |
| `inventory_reservations` | Order/store/variant/quantity, expiry and release times. |
| `order_status_events` | Append-only from/to status, actor, reason, metadata, occurrence time. |
| `payments`, `payment_events` | Payment attempts and provider webhook events; unique provider event ID; no raw card data. |
| `wallets`, `wallet_transactions` | Wallet account and immutable idempotent ledger entries. Balance is a derived/cached total. |
| `picking_tasks`, `picking_task_items` | Picker assignment, task status, picked quantity, out-of-stock and notes. |
| `delivery_tasks`, `delivery_location_events` | Partner assignment/status/proof reference and privacy-controlled location history. |
| `coupons`, `coupon_redemptions` | Campaign rules and per-customer/order redemption; enforce limits transactionally. |
| `notifications` | Recipient, channel/template, provider reference and delivery status. |
| `ratings` | Order/customer/partner/store scores and comment; enforce permitted one-time rating policy. |
| `audit_logs` | Actor/action/entity/redacted metadata/time for sensitive operations. |
| `outbox_messages` | Business event committed alongside database mutation, then published/retried idempotently. |

## Current EF model mapping

The implemented model includes `Product`, `InventoryItem`, `Cart`, `CartLine`, `Order`, `OrderLine`, `OutboxMessage`, `RiderProfile`, `KycDocument`, `ReplacementRequest`, `DeliveryProof`, `OrderLocation`, `Complaint`, `Refund`, `InventoryBatch`, `StaffShift`, `CashSettlement`, `Coupon`, `LoyaltyAccount`, `PushSubscription`, `AuditEntry`, `StoreBranch`, `QualityCheck`, `Handover`, `CustomerAddress`, `PaymentRecord`, `Notification`, and additional support/admin entities. See `backend/src/Minto.Api/Data/MintoDbContext.cs` for actual sets and constraints.

## Persistence provider switch

- Development currently selects EF Core InMemory when the host environment is Development.
- Non-Development selects Npgsql using the `Minto` connection string and applies migrations at startup.
- Configuration provider switching is not a substitute for database compatibility testing. InMemory does not enforce PostgreSQL foreign keys, unique constraints, transaction behavior, or SQL/geospatial semantics.
- Production should use reviewed EF migrations, deployment-controlled migration execution, backup/restore rehearsal, and a database integration-test job.

## Migration and data rules

1. Model changes include migration and tests in the same change.
2. Test migrations from empty DB and supported prior schema; do not call `EnsureCreated` in production.
3. Store monetary fields with explicit precision/currency. Never use binary floating point.
4. Snapshot catalog descriptions and prices on order items to preserve purchase history.
5. Reserve stock and create order atomically; use PostgreSQL concurrency controls for simultaneous checkouts.
6. Wallet/inventory/payment audit records are append-only; corrections use reversal entries, not destructive edits.

## Next steps

- [Architecture](architecture.md) · [API](api-contract.md) · [Testing](testing.md) · [Deployment](deployment-and-operations.md)
