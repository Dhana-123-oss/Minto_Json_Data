# Backend module reference

**Purpose:** provide module-level ownership, API surfaces, and data boundaries for the target ASP.NET Core modular monolith.
**Audience:** backend engineers, frontend engineers, QA, technical writers.
**Prerequisites:** [Architecture](architecture.md), [API contract](api-contract.md), [Data model](data-model.md).

> This is a target boundary guide. The current repository groups most optional/business operations in `Features`; the named modules below are not all separately implemented assemblies.

## Auth

**Purpose:** authenticate users and issue/validate access. **Responsibilities:** OTP request/verify, JWT issuance/validation, refresh rotation/revocation, lockout and role claims. **API:** current `/api/v1/identity/*`; production refresh/session endpoints remain to implement. **Data:** `users`, `otp_challenges`, refresh sessions, login audit. **Next:** [Security](security.md).

## Users

**Purpose:** role-specific user profiles, addresses and assignments. **Responsibilities:** customer profile, KYC metadata, picker/manager/partner lifecycle, store-scoped memberships. **API:** current `/api/v1/features/addresses`, rider/KYC and staff routes. **Data:** users, addresses, partner/picker profiles, staff assignments. Enforce own-resource and store scope in API policies.

## Catalog

**Purpose:** product discovery and SKU master. **Responsibilities:** categories, products, variants, barcodes, active state and media references. **API:** `/api/v1/commerce/products`, admin catalog under `/api/v1/features/catalog/products`. **Data:** categories/products/variants and asset metadata.

## Inventory

**Purpose:** store stock availability, reservations and auditability. **Responsibilities:** stock intake/adjustment, low-stock alerts, checkout reservation/release, picker discrepancy. **API:** catalog stock update and inventory-alert feature routes. **Data:** inventory, inventory batches, inventory transactions, order reservations. In production, use atomic PostgreSQL writes and transaction history.

## Pricing

**Purpose:** calculate customer-visible unit prices and order totals. **Responsibilities:** effective store price, promotion eligibility, tax/fees and checkout quote. **API:** current product price is exposed by product API; complete quote/coupon contract is a planned boundary. **Data:** store prices, coupon rules/redemptions, pricing snapshots on order.

## Cart

**Purpose:** maintain customer’s pre-checkout selection. **Responsibilities:** quantity validation, availability display, cart totals and checkout revalidation. **API:** `/api/v1/commerce/cart` and `/items/{productId}`. **Data:** carts/cart lines. Cart values are not an authority for final checkout price.

## Orders

**Purpose:** authoritative order lifecycle and customer history. **Responsibilities:** idempotent create, state transition, cancellation eligibility, snapshots, status history and customer visibility. **API:** `/api/v1/commerce/orders` and role-scoped operations. **Data:** orders, order items, status events, idempotency keys, outbox records.

## Payments

**Purpose:** provider-backed payment attempts, webhook handling, refunds and reconciliation. **Responsibilities:** create/verify payment intent, signature verification, deduplication, refund request/result, settlement reconciliation. **API:** `/api/v1/features/payments` and refund routes currently exist as a prototype; production Razorpay integration remains to implement. **Data:** payment attempts/events/refunds. Never store payment credentials.

## Wallet

**Purpose:** internal stored-value accounting. **Responsibilities:** idempotent credits/debits, balance projection, reversal and reconciliation. **API:** wallet-specific stable contract is not yet exposed as a complete production API. **Data:** wallet accounts and immutable transaction ledger. Do not represent loyalty points as a money wallet.

## DeliveryDispatch

**Purpose:** allocate a fulfilling store and eligible partner. **Responsibilities:** geospatial eligibility, ETA/workload ranking, expiring offers, atomic acceptance, fallback/escalation and live location. **API:** rider queues, assignment, availability/location feature routes. **Data:** stores/zones, delivery tasks/offers, partner location. Current assignment surface is not a complete nearest-partner engine. See [Dispatch](dispatch.md).

## Notifications

**Purpose:** deliver status and campaign messages. **Responsibilities:** FCM/SMS/email adapters, retry/deduplication, preferences and delivery receipts. **API:** push subscription and notification routes. **Data:** notification records, outbox, provider references. External side effects should be triggered after commit.

## Analytics

**Purpose:** operational metrics and business reports. **Responsibilities:** order funnel, SLA, stock-outs, cancellations, partner/picker performance. **API:** admin summary/reports/export endpoints. **Data:** read models or snapshots; never become source of truth for transactions.

## Admin

**Purpose:** governed platform/store administration. **Responsibilities:** store/zone/user/catalog/campaign management, disputes/refunds, RBAC, audit and settlements. **API:** `/api/v1/operations/admin/*` plus feature routes. **Data:** configuration and audit records. Require resource scope, privileged authorization, and reasoned audit entries.

## Next steps

- [Modules and apps](modules-and-apps.md) · [Database](data-model.md) · [API](api-contract.md) · [Security](security.md)
